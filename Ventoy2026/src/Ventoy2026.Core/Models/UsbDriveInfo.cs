using System.Text.Json.Serialization;

namespace Ventoy2026.Core.Models;

/// <summary>
/// Represents a removable USB storage device detected on Windows or Linux.
/// </summary>
public sealed record UsbDriveInfo
{
    /// <summary>
    /// Platform-specific device identifier (e.g., "\\.\PhysicalDrive2" or "/dev/sdb").
    /// </summary>
    public required string DevicePath { get; init; }

    /// <summary>
    /// Windows physical drive index (e.g., 2 for PhysicalDrive2), or null on Linux.
    /// </summary>
    public int? PhysicalDriveNumber { get; init; }

    /// <summary>
    /// Identifier of the hardware, to know later whether it is still the same drive. Null if the system does not give it.
    /// </summary>
    public string? HardwareId { get; init; }

    /// <summary>Gets a value indicating whether it is connected by USB, and not only removable, like a card.</summary>
    public bool IsUsb { get; init; }

    /// <summary>
    /// Primary drive letter on Windows (e.g., "E:") or block path on Linux (e.g., "/dev/sdb").
    /// </summary>
    public required string DriveLetterOrMount { get; init; }

    /// <summary>
    /// Human-readable product/model name or volume label.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// Volume label of the first data partition, if mounted/readable.
    /// </summary>
    public string? VolumeLabel { get; init; }

    /// <summary>
    /// Mounted filesystem root of Partition 1 (e.g., "E:\\" on Windows or "/media/user/Ventoy" on Linux),
    /// used in Phase 2+ to copy bootable images and manage /ventoy/ventoy.json.
    /// </summary>
    public string? DataPartitionMountPoint { get; init; }

    /// <summary>
    /// Total capacity in bytes.
    /// </summary>
    public long SizeBytes { get; init; }

    /// <summary>
    /// Whether Ventoy is currently installed on this USB drive.
    /// </summary>
    public bool IsVentoyInstalled { get; init; }

    /// <summary>
    /// Detected Ventoy version string if installed (e.g., "1.0.99").
    /// </summary>
    public string? InstalledVentoyVersion { get; init; }

    /// <summary>
    /// Detected partition style if already installed ("MBR" or "GPT").
    /// </summary>
    public PartitionStyle? ExistingPartitionStyle { get; init; }

    /// <summary>
    /// Formatted capacity string (e.g., "64.0 GB").
    /// </summary>
    [JsonIgnore]
    public string FormattedSize => FormatSize(SizeBytes);

    /// <summary>Says whether two readings are of the same drive, and not of another one that took its place.</summary>
    /// <param name="other">The other reading.</param>
    /// <returns>Whether it is the same drive.</returns>
    public bool IsSameDevice(UsbDriveInfo other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return DevicePath == other.DevicePath
            && HardwareIdentity.Clean(HardwareId) == HardwareIdentity.Clean(other.HardwareId)
            && IsUsb == other.IsUsb
            && Name == other.Name
            && SizeBytes == other.SizeBytes;
    }

    public string GetDisplayLabel(string installedSuffix)
    {
        var baseName = string.IsNullOrWhiteSpace(VolumeLabel)
            ? Name
            : $"{Name} [{VolumeLabel}]";

        var versionTag = IsVentoyInstalled
            ? string.IsNullOrWhiteSpace(InstalledVentoyVersion)
                ? $" ({installedSuffix})"
                : $" ({installedSuffix} v{InstalledVentoyVersion})"
            : string.Empty;

        return $"{DriveLetterOrMount} - {baseName} ({FormattedSize}){versionTag}";
    }

    public static string FormatSize(long bytes)
    {
        if (bytes <= 0) return "0 B";
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        double value = bytes;
        int idx = 0;
        while (value >= 1024 && idx < units.Length - 1)
        {
            value /= 1024;
            idx++;
        }
        return $"{value:0.#} {units[idx]}";
    }
}
