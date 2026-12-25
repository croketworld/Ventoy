using System.Security;
using System.Text;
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
        if (VentoyDriveFiles.GetMountRoot(drive) is not { } mountRoot || !Directory.Exists(mountRoot))
        {
            throw new VentoyConfigurationException(localization.T("images.error.not_mounted", drive.DriveLetterOrMount));
        }

        var root = await VentoyDriveFiles.ReadAsync(VentoyDriveFiles.GetJsonPath(drive)!, localization, cancellationToken);
        var list = new List<UnattendedAssignment>();
        foreach (var item in (root["auto_install"] as JsonArray ?? []).OfType<JsonObject>())
        {
            if (VentoyDriveFiles.GetText(item["image"]) is not { } image)
            {
                continue;
            }

            list.Add(new UnattendedAssignment
            {
                Image = VentoyImageFormats.NormalizeVentoyPath(image),
                Templates = ReadTemplates(item),
                AutoSel = VentoyDriveFiles.GetNumber(item["autosel"]) ?? 1,
                Timeout = VentoyDriveFiles.GetNumber(item["timeout"]) ?? 10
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

        if (UnattendedRules.FindProblem(profile) is { } problem)
        {
            return OperationResult.Fail(localization.T(problem));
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

        var mountRoot = VentoyDriveFiles.GetMountRoot(drive);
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

        // The configuration is read before writing the script: if it is broken, nothing is left halfway.
        var jsonPath = VentoyDriveFiles.GetJsonPath(drive)!;
        var root = await VentoyDriveFiles.ReadAsync(jsonPath, localization, cancellationToken);
        Directory.CreateDirectory(scriptsDir);
        await File.WriteAllTextAsync(scriptDiskPath, scriptContent, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), cancellationToken);

        var autoInstallArr = root["auto_install"] as JsonArray ?? new JsonArray();

        // Replace existing binding for the same image if present
        for (int i = autoInstallArr.Count - 1; i >= 0; i--)
        {
            if (autoInstallArr[i] is JsonObject existing &&
                string.Equals(
                    VentoyImageFormats.NormalizeVentoyPath(VentoyDriveFiles.GetText(existing["image"]) ?? string.Empty),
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
        await VentoyDriveFiles.WriteAsync(jsonPath, root, cancellationToken);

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

        var mountRoot = VentoyDriveFiles.GetMountRoot(drive);
        var jsonPath = VentoyDriveFiles.GetJsonPath(drive);
        if (mountRoot is null || jsonPath is null || !File.Exists(jsonPath))
        {
            return new OperationResult
            {
                Success = false,
                ExitCode = 2,
                Message = localization.T("unattended.not_found", normImage)
            };
        }

        var root = await VentoyDriveFiles.ReadAsync(jsonPath, localization, cancellationToken);
        if (root["auto_install"] is not JsonArray arr)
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
                    VentoyImageFormats.NormalizeVentoyPath(VentoyDriveFiles.GetText(obj["image"]) ?? string.Empty),
                    normImage,
                    StringComparison.OrdinalIgnoreCase))
            {
                scriptsToDelete.AddRange(ReadTemplates(obj));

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

        await VentoyDriveFiles.WriteAsync(jsonPath, root, cancellationToken);

        if (deleteScriptFile)
        {
            // Only what this program wrote and no other image uses.
            var stillUsed = arr.OfType<JsonObject>().SelectMany(ReadTemplates).ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var script in scriptsToDelete.Where(path => path.StartsWith("/ventoy/scripts/", StringComparison.OrdinalIgnoreCase) && !stillUsed.Contains(path)))
            {
                if (VentoyDriveFiles.Resolve(Path.Combine(mountRoot, "ventoy", "scripts"), script["/ventoy/scripts/".Length..]) is { } path)
                {
                    File.Delete(path);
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
        var keyboard = XmlEsc(UnattendedRules.GetWindowsKeyboard(p));
        var host = XmlEsc(p.ComputerName);
        var user = XmlEsc(p.Username);
        var pass = XmlEsc(p.Password);
        var tz = XmlEsc(UnattendedRules.GetWindowsTimeZone(p));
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
      <InputLocale>{keyboard}</InputLocale>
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
    layout: "{p.KeyboardLayout}"
  timezone: "{UnattendedRules.GetLinuxTimeZone(p)}"
  identity:
    hostname: "{p.ComputerName}"
    username: "{p.Username}"
    password: "{UnattendedPassword.HashForLinux(p.Password)}"
  ssh:
    install-server: {(p.EnableSsh ? "true" : "false")}
    allow-pw: {(p.EnableSsh ? "true" : "false")}
{(p.AutoPartitionDisk ? "  storage:\n    layout:\n      name: lvm" : "  interactive-sections:\n    - storage")}
  updates: security
""";

    private const string DebianDisk = """
d-i partman-auto/method string regular
d-i partman-auto/choose_recipe select atomic
d-i partman-partitioning/confirm_write_new_label boolean true
d-i partman/choose_partition select finish
d-i partman/confirm boolean true
d-i partman/confirm_nooverwrite boolean true
""";

    // With "clearpart --all", every disk of the computer would be erased, the USB drive included.
    // The disk is only chosen if there is a single one inside. If not, the installer asks.
    private const string FedoraDisk = """
%include /tmp/ventoy2026-disk.ks

%pre
touch /tmp/ventoy2026-disk.ks
disks=$(lsblk -dnP -o NAME,TYPE,TRAN,RM | grep 'TYPE="disk"' | grep 'RM="0"' | grep -v 'TRAN="usb"' | grep -v 'NAME="zram' | sed 's/^NAME="\([^"]*\)".*/\1/')
if [ "$(echo $disks | wc -w)" -eq 1 ]; then
  echo "ignoredisk --only-use=$disks" > /tmp/ventoy2026-disk.ks
  echo "clearpart --all --initlabel --drives=$disks" >> /tmp/ventoy2026-disk.ks
  echo "autopart --type=lvm" >> /tmp/ventoy2026-disk.ks
fi
%end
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
d-i time/zone string {UnattendedRules.GetLinuxTimeZone(p)}
{(p.AutoPartitionDisk ? DebianDisk : "# The installer asks how to partition the disk.")}
tasksel tasksel/first multiselect standard{(p.EnableSsh ? ", ssh-server" : "")}
d-i finish-install/reboot_in_progress note
""";

    private static string BuildFedoraKickstart(UnattendedProfile p) => $"""
# Generated by Ventoy 2026 by CroketWorld (https://croket.tech)
lang {p.Locale.Replace('-', '_')}.UTF-8
keyboard {p.KeyboardLayout}
timezone {UnattendedRules.GetLinuxTimeZone(p)} --utc
network --bootproto=dhcp --hostname={p.ComputerName}
user --name={p.Username} --groups=wheel --password={UnattendedPassword.HashForLinux(p.Password)} --iscrypted
{(p.AutoPartitionDisk ? FedoraDisk : "# The installer asks how to partition the disk.")}
{(p.EnableSsh ? "services --enabled=sshd" : "")}
reboot

%packages
@^minimal-environment
{(p.EnableSsh ? "openssh-server" : "")}
%end
""";

    private static string XmlEsc(string value) => SecurityElement.Escape(value) ?? string.Empty;

    /// <summary>Reads the scripts of an image. Ventoy accepts one or several.</summary>
    private static List<string> ReadTemplates(JsonObject entry)
    {
        IEnumerable<JsonNode?> nodes = entry["template"] is JsonArray several ? several : new[] { entry["template"] };
        return [.. nodes.Select(VentoyDriveFiles.GetText).OfType<string>().Select(VentoyImageFormats.NormalizeVentoyPath)];
    }
}
