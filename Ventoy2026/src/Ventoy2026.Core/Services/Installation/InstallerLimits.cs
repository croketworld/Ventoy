using System.Text.RegularExpressions;
using Ventoy2026.Core.Models;

namespace Ventoy2026.Core.Services.Installation;

/// <summary>
/// What the original installer can do in each system. An option that it would ignore is refused before
/// touching the disk, instead of saying that it was applied.
/// </summary>
public static partial class InstallerLimits
{
    private const int KiB = 1024;

    /// <summary>Gives the cluster sizes that can be applied.</summary>
    /// <param name="fileSystem">File system.</param>
    /// <param name="isWindows">Whether the system is Windows.</param>
    /// <returns>The sizes. The default is always there.</returns>
    public static IReadOnlyList<ClusterSizeOption> GetClusterSizes(FileSystemType fileSystem, bool isWindows)
    {
        var maximum = (isWindows, fileSystem) switch
        {
            (true, _) => 0,
            (_, FileSystemType.ExFat) => 32 * KiB * KiB,
            (_, FileSystemType.Ntfs) => 2 * KiB * KiB,
            (_, FileSystemType.Fat32) => 64 * KiB,
            _ => 0
        };
        return [.. ClusterSizeOption.All.Where(option => option.IsDefault || option.SizeInBytes <= maximum)];
    }

    /// <summary>Finds an option that cannot be applied.</summary>
    /// <param name="options">What the user wants.</param>
    /// <param name="isWindows">Whether the system is Windows.</param>
    /// <returns>Key of the message, or null if everything can be done.</returns>
    public static string? FindProblem(InstallOptions options, bool isWindows)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (isWindows && options.FileSystem > FileSystemType.Udf)
        {
            return "install.unsupported.fs";
        }

        if (!GetClusterSizes(options.FileSystem, isWindows).Contains(options.ClusterSize))
        {
            return "install.unsupported.cluster";
        }

        if (!options.AlignPartition4Kb)
        {
            return "install.unsupported.align";
        }

        if (isWindows)
        {
            return options.VolumeLabel == "Ventoy" ? null : "install.unsupported.label";
        }

        // The script of Ventoy splits its arguments at the spaces, so a label with them could name another disk.
        return ValidLabel().IsMatch(options.VolumeLabel) ? null : "install.invalid.label";
    }

    /// <summary>Gives the program that formats the data partition in Linux when it is not the default exFAT.</summary>
    /// <param name="options">What the user wants.</param>
    /// <param name="partition">Partition.</param>
    /// <returns>The program, or null if it is not needed.</returns>
    public static ProcessRequest? CreateFormatRequest(InstallOptions options, string partition)
    {
        ArgumentNullException.ThrowIfNull(options);
        var label = options.VolumeLabel;
        var cluster = options.ClusterSize.SizeInBytes;
        var size = cluster?.ToString(System.Globalization.CultureInfo.InvariantCulture);
        return options.FileSystem switch
        {
            FileSystemType.ExFat when cluster is null => null,
            FileSystemType.ExFat => new("mkfs.exfat", ["-L", label, "-c", size!, partition]),
            FileSystemType.Ntfs => new("mkfs.ntfs", size is null ? ["-Q", "-L", label, partition] : ["-Q", "-L", label, "-c", size, partition]),
            FileSystemType.Fat32 => new("mkfs.vfat", cluster is null ? ["-F", "32", "-n", label, partition] : ["-F", "32", "-n", label, "-s", $"{cluster / 512}", partition]),
            FileSystemType.Udf => new("mkudffs", [$"--label={label}", partition]),
            FileSystemType.Ext4 => new("mkfs.ext4", ["-F", "-L", label, partition]),
            FileSystemType.Ext3 => new("mkfs.ext3", ["-F", "-L", label, partition]),
            FileSystemType.Ext2 => new("mkfs.ext2", ["-F", "-L", label, partition]),
            FileSystemType.Btrfs => new("mkfs.btrfs", ["-f", "-L", label, partition]),
            _ => new("mkfs.xfs", ["-f", "-L", label, partition])
        };
    }

    /// <summary>Gives the first partition of a disk in Linux.</summary>
    /// <param name="disk">Disk.</param>
    /// <returns>The partition.</returns>
    public static string GetFirstPartition(string disk)
    {
        ArgumentException.ThrowIfNullOrEmpty(disk);
        return char.IsAsciiDigit(disk[^1]) ? $"{disk}p1" : $"{disk}1";
    }

    [GeneratedRegex("^[A-Za-z0-9_][A-Za-z0-9_-]{0,10}$")]
    private static partial Regex ValidLabel();
}
