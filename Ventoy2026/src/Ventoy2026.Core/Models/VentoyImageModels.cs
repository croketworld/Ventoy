using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;

namespace Ventoy2026.Core.Models;

/// <summary>
/// Supported bootable image formats recognized by Ventoy.
/// </summary>
public static class VentoyImageFormats
{
    public static readonly IReadOnlyList<string> SupportedExtensions =
    [
        ".iso",
        ".wim",
        ".img",
        ".vhd",
        ".vhdx",
        ".efi",
        ".vtoy"
    ];

    public static bool IsSupported(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath)) return false;
        var ext = Path.GetExtension(filePath.Trim());
        return SupportedExtensions.Any(e => e.Equals(ext, StringComparison.OrdinalIgnoreCase));
    }

    public static string NormalizeVentoyPath(string relativePath)
    {
        ArgumentNullException.ThrowIfNull(relativePath);
        var clean = relativePath.Trim().Replace('\\', '/');
        while (clean.Contains("//", StringComparison.Ordinal))
        {
            clean = clean.Replace("//", "/", StringComparison.Ordinal);
        }
        if (!clean.StartsWith('/', StringComparison.Ordinal))
        {
            clean = "/" + clean;
        }
        return clean;
    }
}

/// <summary>
/// Ventoy boot menu presentation mode (VTOY_DEFAULT_MENU_MODE in ventoy.json).
/// </summary>
public enum VentoyMenuMode
{
    ListView = 0,
    TreeView = 1
}

/// <summary>
/// Represents a bootable image stored on Partition 1 of a Ventoy USB drive.
/// </summary>
public sealed record BootImageInfo
{
    /// <summary>
    /// Normalized Ventoy path relative to Partition 1 root (e.g., "/ISO/ubuntu-24.04.iso").
    /// </summary>
    public required string RelativePath { get; init; }

    /// <summary>
    /// File name without directory prefix.
    /// </summary>
    public required string FileName { get; init; }

    /// <summary>
    /// File size in bytes.
    /// </summary>
    public long SizeBytes { get; init; }

    /// <summary>
    /// Lowercase extension (e.g., ".iso", ".wim").
    /// </summary>
    public required string Extension { get; init; }

    /// <summary>
    /// Optional friendly menu alias defined in /ventoy/ventoy.json (menu_alias).
    /// </summary>
    public string? Alias { get; init; }

    /// <summary>
    /// 1-based position in the Ventoy boot menu order.
    /// </summary>
    public int OrderIndex { get; init; }

    /// <summary>
    /// True if configured as VTOY_DEFAULT_IMAGE in /ventoy/ventoy.json.
    /// </summary>
    public bool IsDefault { get; init; }

    [JsonIgnore]
    public string FormattedSize => UsbDriveInfo.FormatSize(SizeBytes);

    [JsonIgnore]
    public string DisplayName => string.IsNullOrWhiteSpace(Alias) ? FileName : $"{Alias} ({FileName})";
}

/// <summary>
/// Represents the boot menu load order and presentation configuration stored in /ventoy/ventoy.json.
/// </summary>
public sealed class VentoyBootMenuConfig
{
    /// <summary>
    /// Explicit load order written to Ventoy's "image_list" array.
    /// </summary>
    [SuppressMessage("Usage", "CA2227:Collection properties should be read only", Justification = "Mutable DTO for ventoy.json menu configuration.")]
    public IList<string> ImageOrder { get; set; } = [];

    /// <summary>
    /// Optional friendly aliases keyed by normalized Ventoy path ("/path/to/image.iso").
    /// </summary>
    [SuppressMessage("Usage", "CA2227:Collection properties should be read only", Justification = "Mutable DTO for ventoy.json menu configuration.")]
    public IDictionary<string, string> Aliases { get; set; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Default highlighted/booted image (VTOY_DEFAULT_IMAGE).
    /// </summary>
    public string? DefaultImage { get; set; }

    /// <summary>
    /// Auto-boot timeout in seconds (VTOY_MENU_TIMEOUT). 0 disables timeout.
    /// </summary>
    public int MenuTimeoutSeconds { get; set; }

    /// <summary>
    /// ListView (0) or TreeView (1) (VTOY_DEFAULT_MENU_MODE).
    /// </summary>
    public VentoyMenuMode DefaultMenuMode { get; set; } = VentoyMenuMode.ListView;
}
