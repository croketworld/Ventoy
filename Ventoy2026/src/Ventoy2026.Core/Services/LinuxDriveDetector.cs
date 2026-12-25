using System.Text.Json;
using Ventoy2026.Core.Models;
using Ventoy2026.Core.Services.Installation;

namespace Ventoy2026.Core.Services;

/// <summary>Reads the USB drives with lsblk. A disk with the system on it is never offered.</summary>
/// <param name="runner">Runs the programs.</param>
/// <param name="toolExists">Says whether a program is installed.</param>
public sealed class LinuxDriveDetector(IProcessRunner runner, Func<string, bool> toolExists) : IDriveDetector
{
    private const long VentoyPartitionBytes = 33_554_432;
    private static readonly string[] SystemMounts = ["/", "/boot", "/boot/efi", "/usr", "/var", "/home", "[SWAP]"];

    private static readonly (FileSystemType Type, string Tool)[] OptionalFileSystems =
    [
        (FileSystemType.Ntfs, "mkfs.ntfs"),
        (FileSystemType.Fat32, "mkfs.vfat"),
        (FileSystemType.Udf, "mkudffs"),
        (FileSystemType.Ext4, "mkfs.ext4"),
        (FileSystemType.Ext3, "mkfs.ext3"),
        (FileSystemType.Ext2, "mkfs.ext2"),
        (FileSystemType.Btrfs, "mkfs.btrfs"),
        (FileSystemType.Xfs, "mkfs.xfs")
    ];

    /// <summary>Looks for a program in the folders of PATH and in the ones of the administrator.</summary>
    /// <param name="tool">Program.</param>
    /// <returns>Whether it is there.</returns>
    public static bool IsInstalled(string tool) =>
        $"{Environment.GetEnvironmentVariable("PATH")}:/usr/sbin:/sbin:/usr/bin:/bin"
            .Split(':', StringSplitOptions.RemoveEmptyEntries)
            .Any(folder => File.Exists(Path.Combine(folder, tool)));

    /// <inheritdoc />
    public IReadOnlyList<FileSystemType> GetAvailableFileSystems() =>
        [FileSystemType.ExFat, .. OptionalFileSystems.Where(item => toolExists(item.Tool)).Select(item => item.Type)];

    /// <inheritdoc />
    public async Task<IReadOnlyList<UsbDriveInfo>> GetConnectedUsbDrivesAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var request = new ProcessRequest("lsblk", ["-J", "-b", "-o", "NAME,PATH,TRAN,RM,TYPE,SIZE,MODEL,SERIAL,WWN,LABEL,PTTYPE,MOUNTPOINT"]);
        var outcome = await runner.RunAsync(request).ConfigureAwait(false);
        if (outcome.ExitCode != 0)
        {
            throw new DriveDetectionException(outcome.Error.Trim());
        }

        try
        {
            using var document = JsonDocument.Parse(outcome.Output);
            return [.. document.RootElement.GetProperty("blockdevices").EnumerateArray().Where(IsUsbDrive).Select(ReadDisk)];
        }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException or KeyNotFoundException)
        {
            throw new DriveDetectionException(exception.Message, exception);
        }
    }

    private static bool IsUsbDrive(JsonElement device) =>
        ReadText(device, "type") == "disk"
        && ReadText(device, "path") is not null
        && ReadSize(device) > 0
        && (IsConnectedByUsb(device) || IsRemovable(device))
        && !HoldsTheSystem(device);

    private static bool IsConnectedByUsb(JsonElement device) => ReadText(device, "tran") == "usb";

    private static bool HoldsTheSystem(JsonElement device) =>
        SystemMounts.Contains(ReadText(device, "mountpoint")) || GetChildren(device).Exists(HoldsTheSystem);

    private static bool IsRemovable(JsonElement device) =>
        device.TryGetProperty("rm", out var value) && (value.ValueKind == JsonValueKind.True || (value.ValueKind == JsonValueKind.String && value.GetString() == "1"));

    private static UsbDriveInfo ReadDisk(JsonElement device)
    {
        var path = ReadText(device, "path")!;
        var partitions = GetChildren(device);
        return new UsbDriveInfo
        {
            DevicePath = path,
            IsUsb = IsConnectedByUsb(device),
            HardwareId = HardwareIdentity.Clean($"{ReadText(device, "wwn")}|{ReadText(device, "serial")}"),
            DriveLetterOrMount = path,
            Name = ReadText(device, "model") ?? "USB Storage Device",
            VolumeLabel = partitions.Count > 0 ? ReadText(partitions[0], "label") : null,
            DataPartitionMountPoint = partitions.Count > 0 ? ReadText(partitions[0], "mountpoint") : null,
            SizeBytes = ReadSize(device),
            IsVentoyInstalled = HasVentoy(partitions),
            ExistingPartitionStyle = ReadText(device, "pttype") switch
            {
                "gpt" => PartitionStyle.Gpt,
                "dos" => PartitionStyle.Mbr,
                _ => null
            }
        };
    }

    /// <summary>Ventoy uses the second partition, with exactly 32 MiB. Its label is not always readable, but another one rules it out.</summary>
    private static bool HasVentoy(List<JsonElement> partitions) =>
        partitions.Count >= 2
        && ReadSize(partitions[1]) == VentoyPartitionBytes
        && (ReadText(partitions[1], "label") ?? "VTOYEFI") == "VTOYEFI";

    private static List<JsonElement> GetChildren(JsonElement device) =>
        device.TryGetProperty("children", out var children) && children.ValueKind == JsonValueKind.Array ? [.. children.EnumerateArray()] : [];

    private static long ReadSize(JsonElement device) =>
        device.TryGetProperty("size", out var size) && size.ValueKind == JsonValueKind.Number ? size.GetInt64() : 0;

    private static string? ReadText(JsonElement device, string name)
    {
        var text = device.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString()?.Trim() : null;
        return string.IsNullOrEmpty(text) ? null : text;
    }
}
