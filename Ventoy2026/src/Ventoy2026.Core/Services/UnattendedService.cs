using System.Security;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Ventoy2026.Core.Localization;
using Ventoy2026.Core.Models;

namespace Ventoy2026.Core.Services;

/// <summary>
/// Cross-platform .NET 11 generator and manager for Ventoy's official "auto_install" plugin.
/// Writes generated scripts under <USB>/ventoy/scripts/ and updates /ventoy/ventoy.json
/// while preserving all other sections (control, image_list, menu_alias, theme, etc.).
/// </summary>
public sealed class UnattendedService(LocalizationService localization) : IUnattendedService
{
    private static readonly JsonSerializerOptions PrettyJsonOptions = new()
    {
        WriteIndented = true
    };

    public string GenerateScriptContent(UnattendedProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        if (string.IsNullOrWhiteSpace(profile.Password) || UnattendedPassword.IsPubliclyKnown(profile.Password))
        {
            throw new ArgumentException("The profile needs a password that is not publicly known.", nameof(profile));
        }

        return profile.OsFamily switch
        {
            UnattendedOsFamily.Windows11 => BuildWindowsAutounattendXml(profile, isWin11: true),
            UnattendedOsFamily.Windows10 => BuildWindowsAutounattendXml(profile, isWin11: false),
            UnattendedOsFamily.UbuntuAutoinstall => BuildUbuntuAutoinstallYaml(profile),
            UnattendedOsFamily.DebianPreseed => BuildDebianPreseed(profile),
            UnattendedOsFamily.FedoraKickstart => BuildFedoraKickstart(profile),
            _ => BuildWindowsAutounattendXml(profile, isWin11: true)
        };
    }

    public async Task<IReadOnlyList<UnattendedAssignment>> ListAssignmentsAsync(
        UsbDriveInfo drive,
        CancellationToken cancellationToken = default)
    {
        var jsonPath = GetVentoyJsonPath(drive);
        if (jsonPath is null || !File.Exists(jsonPath))
        {
            return [];
        }

        string raw;
        try { raw = await File.ReadAllTextAsync(jsonPath, cancellationToken); }
        catch (IOException) { return []; }
        catch (UnauthorizedAccessException) { return []; }

        JsonNode? parsed;
        try { parsed = JsonNode.Parse(raw); }
        catch (JsonException) { return []; }

        var root = parsed?.AsObject();
        if (root?["auto_install"] is not JsonArray array)
        {
            return [];
        }

        var list = new List<UnattendedAssignment>();
        foreach (var item in array)
        {
            if (item is not JsonObject obj) continue;
            var img = obj["image"]?.GetValue<string>();
            if (string.IsNullOrWhiteSpace(img)) continue;

            var templates = new List<string>();
            var tplNode = obj["template"];
            if (tplNode is JsonArray tplArr)
            {
                foreach (var t in tplArr)
                {
                    var val = t?.GetValue<string>();
                    if (!string.IsNullOrWhiteSpace(val)) templates.Add(VentoyImageFormats.NormalizeVentoyPath(val));
                }
            }
            else if (tplNode is JsonValue tplVal && tplVal.TryGetValue<string>(out var singleTpl) && !string.IsNullOrWhiteSpace(singleTpl))
            {
                templates.Add(VentoyImageFormats.NormalizeVentoyPath(singleTpl));
            }

            var autoSel = obj["autosel"]?.GetValue<int?>() ?? 1;
            var timeout = obj["timeout"]?.GetValue<int?>() ?? 10;

            list.Add(new UnattendedAssignment
            {
                Image = VentoyImageFormats.NormalizeVentoyPath(img),
                Templates = templates,
                AutoSel = autoSel,
                Timeout = timeout
            });
        }

        return list;
    }

    public async Task<OperationResult> CreateAndAssignAsync(
        UsbDriveInfo drive,
        UnattendedProfile profile,
        bool dryRun = false,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(drive);
        ArgumentNullException.ThrowIfNull(profile);

        string? generatedPassword = null;
        if (string.IsNullOrWhiteSpace(profile.Password))
        {
            generatedPassword = UnattendedPassword.Generate();
            profile = profile with { Password = generatedPassword };
        }
        else if (UnattendedPassword.IsPubliclyKnown(profile.Password))
        {
            return new OperationResult
            {
                Success = false,
                ExitCode = 1,
                Message = localization.T("unattended.error.known_password")
            };
        }

        var normImage = VentoyImageFormats.NormalizeVentoyPath(profile.TargetImagePath);
        var scriptFileName = profile.GetDefaultScriptFileName();
        var scriptRelativePath = VentoyImageFormats.NormalizeVentoyPath($"/ventoy/scripts/{scriptFileName}");
        var scriptContent = GenerateScriptContent(profile);

        if (dryRun)
        {
            return new OperationResult
            {
                Success = true,
                ExitCode = 0,
                Message = $"[DRY-RUN] {localization.T("unattended.created", scriptRelativePath, normImage)}"
            };
        }

        var mountRoot = ResolveMountRoot(drive);
        if (mountRoot is null || !Directory.Exists(mountRoot))
        {
            return new OperationResult
            {
                Success = false,
                ExitCode = 3,
                Message = localization.T("images.error.not_mounted", drive.DriveLetterOrMount)
            };
        }

        var scriptsDir = Path.Combine(mountRoot, "ventoy", "scripts");
        var scriptDiskPath = Path.GetFullPath(Path.Combine(scriptsDir, scriptFileName));
        var normalizedMount = Path.GetFullPath(mountRoot);

        if (!scriptDiskPath.StartsWith(normalizedMount, StringComparison.OrdinalIgnoreCase))
        {
            return new OperationResult
            {
                Success = false,
                ExitCode = 5,
                Message = localization.T("images.error.invalid_path", scriptRelativePath)
            };
        }

        Directory.CreateDirectory(scriptsDir);
        await File.WriteAllTextAsync(scriptDiskPath, scriptContent, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), cancellationToken);

        var jsonPath = Path.Combine(mountRoot, "ventoy", "ventoy.json");
        JsonObject root = new();
        if (File.Exists(jsonPath))
        {
            string? existingJson = null;
            try { existingJson = await File.ReadAllTextAsync(jsonPath, cancellationToken); }
            catch (IOException) { existingJson = null; }

            if (existingJson is not null)
            {
                JsonNode? parsed = null;
                try { parsed = JsonNode.Parse(existingJson); }
                catch (JsonException) { parsed = null; }
                root = parsed?.AsObject() ?? new JsonObject();
            }
        }

        var autoInstallArr = root["auto_install"] as JsonArray ?? new JsonArray();

        // Replace existing binding for the same image if present
        for (int i = autoInstallArr.Count - 1; i >= 0; i--)
        {
            if (autoInstallArr[i] is JsonObject existing &&
                string.Equals(
                    VentoyImageFormats.NormalizeVentoyPath(existing["image"]?.GetValue<string>() ?? string.Empty),
                    normImage,
                    StringComparison.OrdinalIgnoreCase))
            {
                autoInstallArr.RemoveAt(i);
            }
        }

        autoInstallArr.Add(new JsonObject
        {
            ["image"] = normImage,
            ["template"] = new JsonArray { scriptRelativePath },
            ["autosel"] = Math.Max(1, profile.AutoSelectIndex),
            ["timeout"] = Math.Max(0, profile.TimeoutSeconds)
        });

        root["auto_install"] = autoInstallArr;
        await File.WriteAllTextAsync(jsonPath, root.ToJsonString(PrettyJsonOptions), cancellationToken);

        return new OperationResult
        {
            Success = true,
            ExitCode = 0,
            Message = localization.T("unattended.created", scriptRelativePath, normImage),
            GeneratedPassword = generatedPassword
        };
    }

    public async Task<OperationResult> RemoveAssignmentAsync(
        UsbDriveInfo drive,
        string relativeImagePath,
        bool deleteScriptFile = true,
        bool dryRun = false,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(drive);
        var normImage = VentoyImageFormats.NormalizeVentoyPath(relativeImagePath);
        if (dryRun)
        {
            return new OperationResult
            {
                Success = true,
                ExitCode = 0,
                Message = $"[DRY-RUN] {localization.T("unattended.removed", normImage)}"
            };
        }

        var mountRoot = ResolveMountRoot(drive);
        var jsonPath = GetVentoyJsonPath(drive);
        if (mountRoot is null || jsonPath is null || !File.Exists(jsonPath))
        {
            return new OperationResult
            {
                Success = false,
                ExitCode = 2,
                Message = localization.T("unattended.not_found", normImage)
            };
        }

        var root = JsonNode.Parse(await File.ReadAllTextAsync(jsonPath, cancellationToken))?.AsObject();
        if (root?["auto_install"] is not JsonArray arr)
        {
            return new OperationResult
            {
                Success = false,
                ExitCode = 2,
                Message = localization.T("unattended.not_found", normImage)
            };
        }

        var scriptsToDelete = new List<string>();
        bool removed = false;

        for (int i = arr.Count - 1; i >= 0; i--)
        {
            if (arr[i] is JsonObject obj &&
                string.Equals(
                    VentoyImageFormats.NormalizeVentoyPath(obj["image"]?.GetValue<string>() ?? string.Empty),
                    normImage,
                    StringComparison.OrdinalIgnoreCase))
            {
                if (obj["template"] is JsonArray tplArr)
                {
                    foreach (var t in tplArr)
                    {
                        var val = t?.GetValue<string>();
                        if (!string.IsNullOrWhiteSpace(val)) scriptsToDelete.Add(val);
                    }
                }
                else if (obj["template"] is JsonValue tplVal && tplVal.TryGetValue<string>(out var s))
                {
                    scriptsToDelete.Add(s);
                }

                arr.RemoveAt(i);
                removed = true;
            }
        }

        if (!removed)
        {
            return new OperationResult
            {
                Success = false,
                ExitCode = 2,
                Message = localization.T("unattended.not_found", normImage)
            };
        }

        if (arr.Count == 0)
        {
            root.Remove("auto_install");
        }

        await File.WriteAllTextAsync(jsonPath, root.ToJsonString(PrettyJsonOptions), cancellationToken);

        if (deleteScriptFile)
        {
            var normalizedMount = Path.GetFullPath(mountRoot);
            foreach (var rel in scriptsToDelete)
            {
                var relOs = VentoyImageFormats.NormalizeVentoyPath(rel).TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
                var diskPath = Path.GetFullPath(Path.Combine(mountRoot, relOs));
                if (diskPath.StartsWith(normalizedMount, StringComparison.OrdinalIgnoreCase) && File.Exists(diskPath))
                {
                    File.Delete(diskPath);
                }
            }
        }

        return new OperationResult
        {
            Success = true,
            ExitCode = 0,
            Message = localization.T("unattended.removed", normImage)
        };
    }

    private static string BuildWindowsAutounattendXml(UnattendedProfile p, bool isWin11)
    {
        var locale = XmlEsc(p.Locale);
        var host = XmlEsc(p.ComputerName);
        var user = XmlEsc(p.Username);
        var pass = XmlEsc(p.Password);
        var tz = XmlEsc(p.TimeZone);
        var keyBlock = string.IsNullOrWhiteSpace(p.ProductKey)
            ? "        <WillShowUI>OnError</WillShowUI>"
            : $"        <Key>{XmlEsc(p.ProductKey)}</Key>\n        <WillShowUI>OnError</WillShowUI>";

        var bypassBlock = isWin11 && p.BypassWin11Requirements
            ? """
      <RunSynchronous>
        <RunSynchronousCommand wcm:action="add">
          <Order>1</Order>
          <Path>reg add HKLM\SYSTEM\Setup\LabConfig /v BypassTPMCheck /t REG_DWORD /d 1 /f</Path>
        </RunSynchronousCommand>
        <RunSynchronousCommand wcm:action="add">
          <Order>2</Order>
          <Path>reg add HKLM\SYSTEM\Setup\LabConfig /v BypassSecureBootCheck /t REG_DWORD /d 1 /f</Path>
        </RunSynchronousCommand>
        <RunSynchronousCommand wcm:action="add">
          <Order>3</Order>
          <Path>reg add HKLM\SYSTEM\Setup\LabConfig /v BypassRAMCheck /t REG_DWORD /d 1 /f</Path>
        </RunSynchronousCommand>
      </RunSynchronous>
"""
            : string.Empty;

        return $"""
<?xml version="1.0" encoding="utf-8"?>
<!-- Generated by Ventoy 2026 by CroketWorld (https://croket.tech) -->
<unattend xmlns="urn:schemas-microsoft-com:unattend" xmlns:wcm="http://schemas.microsoft.com/WMIConfig/2002/State">
  <settings pass="windowsPE">
    <component name="Microsoft-Windows-International-Core-WinPE" processorArchitecture="amd64" publicKeyToken="31bf3856ad364e35" language="neutral" versionScope="nonSxS">
      <SetupUILanguage>
        <UILanguage>{locale}</UILanguage>
      </SetupUILanguage>
      <InputLocale>{locale}</InputLocale>
      <SystemLocale>{locale}</SystemLocale>
      <UILanguage>{locale}</UILanguage>
      <UserLocale>{locale}</UserLocale>
    </component>
    <component name="Microsoft-Windows-Setup" processorArchitecture="amd64" publicKeyToken="31bf3856ad364e35" language="neutral" versionScope="nonSxS">
{bypassBlock}      <UserData>
        <ProductKey>
{keyBlock}
        </ProductKey>
        <AcceptEula>true</AcceptEula>
      </UserData>
    </component>
  </settings>
  <settings pass="specialize">
    <component name="Microsoft-Windows-Shell-Setup" processorArchitecture="amd64" publicKeyToken="31bf3856ad364e35" language="neutral" versionScope="nonSxS">
      <ComputerName>{host}</ComputerName>
      <TimeZone>{tz}</TimeZone>
    </component>
  </settings>
  <settings pass="oobeSystem">
    <component name="Microsoft-Windows-Shell-Setup" processorArchitecture="amd64" publicKeyToken="31bf3856ad364e35" language="neutral" versionScope="nonSxS">
      <OOBE>
        <HideEULAPage>{(p.SkipOobe ? "true" : "false")}</HideEULAPage>
        <HideWirelessSetupInOOBE>{(p.SkipOobe ? "true" : "false")}</HideWirelessSetupInOOBE>
        <ProtectYourPC>3</ProtectYourPC>
      </OOBE>
      <UserAccounts>
        <LocalAccounts>
          <LocalAccount wcm:action="add">
            <Name>{user}</Name>
            <Group>Administrators</Group>
            <Password>
              <Value>{pass}</Value>
              <PlainText>true</PlainText>
            </Password>
          </LocalAccount>
        </LocalAccounts>
      </UserAccounts>
    </component>
  </settings>
</unattend>
""";
    }

    private static string BuildUbuntuAutoinstallYaml(UnattendedProfile p) => $"""
#cloud-config
# Generated by Ventoy 2026 by CroketWorld (https://croket.tech)
autoinstall:
  version: 1
  locale: {p.Locale.Replace('-', '_')}.UTF-8
  keyboard:
    layout: {p.KeyboardLayout}
  identity:
    hostname: {p.ComputerName}
    username: {p.Username}
    password: "{UnattendedPassword.HashForLinux(p.Password)}"
  ssh:
    install-server: {(p.EnableSsh ? "true" : "false")}
    allow-pw: {(p.EnableSsh ? "true" : "false")}
  storage:
    layout:
      name: {(p.AutoPartitionDisk ? "lvm" : "direct")}
  updates: security
""";

    private static string BuildDebianPreseed(UnattendedProfile p) => $"""
# Generated by Ventoy 2026 by CroketWorld (https://croket.tech)
d-i debian-installer/locale string {p.Locale.Replace('-', '_')}.UTF-8
d-i keyboard-configuration/xkb-keymap select {p.KeyboardLayout}
d-i netcfg/choose_interface select auto
d-i netcfg/get_hostname string {p.ComputerName}
d-i netcfg/get_domain string local
d-i passwd/root-login boolean false
d-i passwd/user-fullname string {p.Username}
d-i passwd/username string {p.Username}
d-i passwd/user-password password {p.Password}
d-i passwd/user-password-again password {p.Password}
d-i time/zone string Europe/Madrid
d-i partman-auto/method string {(p.AutoPartitionDisk ? "regular" : "lvm")}
d-i partman-auto/choose_recipe select atomic
d-i partman/confirm boolean true
d-i partman/confirm_nooverwrite boolean true
tasksel tasksel/first multiselect standard{(p.EnableSsh ? ", ssh-server" : "")}
d-i finish-install/reboot_in_progress note
""";

    private static string BuildFedoraKickstart(UnattendedProfile p) => $"""
# Generated by Ventoy 2026 by CroketWorld (https://croket.tech)
lang {p.Locale.Replace('-', '_')}.UTF-8
keyboard {p.KeyboardLayout}
timezone Europe/Madrid --utc
network --bootproto=dhcp --hostname={p.ComputerName}
user --name={p.Username} --groups=wheel --password={p.Password} --plaintext
{(p.AutoPartitionDisk ? "clearpart --all --initlabel\nautopart --type=lvm" : "autopart")}
{(p.EnableSsh ? "services --enabled=sshd" : "")}
reboot

%packages
@^minimal-environment
{(p.EnableSsh ? "openssh-server" : "")}
%end
""";

    private static string XmlEsc(string value) => SecurityElement.Escape(value) ?? string.Empty;

    private static string? ResolveMountRoot(UsbDriveInfo drive)
    {
        if (!string.IsNullOrWhiteSpace(drive.DataPartitionMountPoint))
        {
            return drive.DataPartitionMountPoint;
        }
        if (drive.DriveLetterOrMount.Length == 2 && drive.DriveLetterOrMount[1] == ':')
        {
            return $"{drive.DriveLetterOrMount}\\";
        }
        return null;
    }

    private static string? GetVentoyJsonPath(UsbDriveInfo drive)
    {
        var root = ResolveMountRoot(drive);
        return root is null ? null : Path.Combine(root, "ventoy", "ventoy.json");
    }
}
