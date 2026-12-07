namespace Ventoy2026.Core.Models;

/// <summary>
/// Supported target OS families for Ventoy auto_install unattended scripts.
/// </summary>
public enum UnattendedOsFamily
{
    Windows11,
    Windows10,
    UbuntuAutoinstall,
    DebianPreseed,
    FedoraKickstart
}

/// <summary>
/// User-configured unattended installation profile used to generate
/// autounattend.xml, cloud-init user-data, Debian preseed.cfg, or Kickstart ks.cfg.
/// </summary>
public sealed record UnattendedProfile
{
    public required string TargetImagePath { get; init; }
    public required UnattendedOsFamily OsFamily { get; init; }
    public string ComputerName { get; init; } = "CROKET-PC";
    public string Username { get; init; } = "croket";
    public string Password { get; init; } = "ChangeMe2026!";
    public string Locale { get; init; } = "es-ES";
    public string KeyboardLayout { get; init; } = "es";
    public string TimeZone { get; init; } = "Romance Standard Time";
    public string? ProductKey { get; init; }
    public bool SkipOobe { get; init; } = true;
    public bool BypassWin11Requirements { get; init; } = true;
    public bool EnableSsh { get; init; } = true;
    public bool AutoPartitionDisk { get; init; } = true;
    public int AutoSelectIndex { get; init; } = 1;
    public int TimeoutSeconds { get; init; } = 10;

    public string GetDefaultScriptFileName()
    {
        var baseImageName = Path.GetFileNameWithoutExtension(TargetImagePath.Trim('/'));
        var safeSlug = new string(baseImageName
            .Select(ch => char.IsLetterOrDigit(ch) ? char.ToLowerInvariant(ch) : '_')
            .ToArray())
            .Trim('_');
        if (string.IsNullOrWhiteSpace(safeSlug)) safeSlug = "os";

        return OsFamily switch
        {
            UnattendedOsFamily.Windows11 => $"{safeSlug}_win11_autounattend.xml",
            UnattendedOsFamily.Windows10 => $"{safeSlug}_win10_autounattend.xml",
            UnattendedOsFamily.UbuntuAutoinstall => $"{safeSlug}_ubuntu_user-data.yaml",
            UnattendedOsFamily.DebianPreseed => $"{safeSlug}_debian_preseed.cfg",
            UnattendedOsFamily.FedoraKickstart => $"{safeSlug}_fedora_ks.cfg",
            _ => $"{safeSlug}_unattended.cfg"
        };
    }

    public static bool TryParseOsFamily(string? raw, out UnattendedOsFamily family)
    {
        family = UnattendedOsFamily.Windows11;
        if (string.IsNullOrWhiteSpace(raw)) return false;

        switch (raw.Trim().ToLowerInvariant())
        {
            case "win11":
            case "windows11":
                family = UnattendedOsFamily.Windows11;
                return true;
            case "win10":
            case "windows10":
                family = UnattendedOsFamily.Windows10;
                return true;
            case "ubuntu":
            case "ubuntu-autoinstall":
            case "cloud-init":
                family = UnattendedOsFamily.UbuntuAutoinstall;
                return true;
            case "debian":
            case "preseed":
                family = UnattendedOsFamily.DebianPreseed;
                return true;
            case "fedora":
            case "rhel":
            case "rocky":
            case "kickstart":
                family = UnattendedOsFamily.FedoraKickstart;
                return true;
            default:
                return false;
        }
    }
}

/// <summary>
/// Represents an entry inside Ventoy's official /ventoy/ventoy.json "auto_install" array.
/// </summary>
public sealed record UnattendedAssignment
{
    public required string Image { get; init; }
    public List<string> Templates { get; init; } = [];
    public int AutoSel { get; init; } = 1;
    public int Timeout { get; init; } = 10;
}
