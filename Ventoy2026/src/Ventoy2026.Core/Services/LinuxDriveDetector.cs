using System.ComponentModel;
using System.Diagnostics;
using System.Text.Json;
using Ventoy2026.Core.Models;

namespace Ventoy2026.Core.Services;

/// <summary>
/// Detects removable USB drives on Linux via lsblk and /sys/block,
/// plus dynamically inspects installed mkfs.* utilities for supported filesystems.
/// </summary>
public sealed class LinuxDriveDetector : IDriveDetector
{
    private const long VentoyEfiPartitionBytes = 33_554_432; // Exact 32 MiB VTOYEFI partition

    public IReadOnlyList<FileSystemType> GetAvailableFileSystems()
    {
        // Always offer the core Ventoy filesystems first (exFAT default)
        var available = new List<FileSystemType>
        {
            FileSystemType.ExFat,
            FileSystemType.Ntfs,
            FileSystemType.Fat32,
            FileSystemType.Udf
        };

        // Dynamically detect extra Linux-native filesystems installed on the host
        if (CommandExists("mkfs.ext4")) available.Add(FileSystemType.Ext4);
        if (CommandExists("mkfs.ext3")) available.Add(FileSystemType.Ext3);
        if (CommandExists("mkfs.ext2")) available.Add(FileSystemType.Ext2);
        if (CommandExists("mkfs.btrfs")) available.Add(FileSystemType.Btrfs);
        if (CommandExists("mkfs.xfs")) available.Add(FileSystemType.Xfs);

        return available;
    }

    public async Task<IReadOnlyList<UsbDriveInfo>> GetConnectedUsbDrivesAsync(CancellationToken cancellationToken = default)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "lsblk",
            ArgumentList = { "-J", "-b", "-o", "NAME,PATH,TRAN,RM,TYPE,SIZE,MODEL,LABEL,PTTYPE,MOUNTPOINT" },
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        Process? process = null;
        try { process = Process.Start(psi); }
        catch (Win32Exception) { return []; }
        catch (InvalidOperationException) { return []; }

        if (process is null) return [];
        using (process)
        {
            var stdout = await process.StandardOutput.ReadToEndAsync(cancellationToken);
            await process.WaitForExitAsync(cancellationToken);

            if (process.ExitCode != 0 || string.IsNullOrWhiteSpace(stdout))
            {
                return [];
            }

            JsonDocument? doc = null;
            try { doc = JsonDocument.Parse(stdout); }
            catch (JsonException) { return []; }

            using (doc)
            {
                if (!doc.RootElement.TryGetProperty("blockdevices", out var devices))
                {
                    return [];
                }

                return ParseBlockDevices(devices);
            }
        }
    }

    private static List<UsbDriveInfo> ParseBlockDevices(JsonElement devices)
    {
        var drives = new List<UsbDriveInfo>();

        foreach (var dev in devices.EnumerateArray())
        {
            var type = dev.TryGetProperty("type", out var tp) ? tp.GetString() : null;
            if (!string.Equals(type, "disk", StringComparison.OrdinalIgnoreCase)) continue;

            var tran = dev.TryGetProperty("tran", out var tr) ? tr.GetString() : null;
            var rm = dev.TryGetProperty("rm", out var r) && (r.ValueKind == JsonValueKind.True || (r.ValueKind == JsonValueKind.String && r.GetString() == "1"));

            var isUsb = string.Equals(tran, "usb", StringComparison.OrdinalIgnoreCase) || rm;
            if (!isUsb) continue;

            var path = dev.TryGetProperty("path", out var p) ? p.GetString() : null;
            if (string.IsNullOrWhiteSpace(path)) continue;

            var model = dev.TryGetProperty("model", out var m) ? m.GetString()?.Trim() : null;
            var size = dev.TryGetProperty("size", out var sz) && sz.ValueKind == JsonValueKind.Number
                ? sz.GetInt64()
                : 0;
            var ptType = dev.TryGetProperty("pttype", out var pt) ? pt.GetString() : null;

            string? dataLabel = null;
            string? dataMountPoint = null;
            bool isVentoy = false;

            if (dev.TryGetProperty("children", out var children) && children.ValueKind == JsonValueKind.Array)
            {
                foreach (var child in children.EnumerateArray())
                {
                    var childLabel = child.TryGetProperty("label", out var cl) ? cl.GetString() : null;
                    var childMount = child.TryGetProperty("mountpoint", out var cm) ? cm.GetString() : null;
                    var childSize = child.TryGetProperty("size", out var cs) && cs.ValueKind == JsonValueKind.Number
                        ? cs.GetInt64()
                        : 0;

                    if (string.Equals(childLabel, "VTOYEFI", StringComparison.OrdinalIgnoreCase) ||
                        childSize == VentoyEfiPartitionBytes)
                    {
                        isVentoy = true;
                    }
                    else
                    {
                        if (string.IsNullOrWhiteSpace(dataLabel) && !string.IsNullOrWhiteSpace(childLabel))
                            dataLabel = childLabel.Trim();
                        if (string.IsNullOrWhiteSpace(dataMountPoint) && !string.IsNullOrWhiteSpace(childMount))
                            dataMountPoint = childMount.Trim();
                    }
                }
            }

            PartitionStyle? style = ptType?.Equals("gpt", StringComparison.OrdinalIgnoreCase) == true
                ? PartitionStyle.Gpt
                : ptType?.Equals("dos", StringComparison.OrdinalIgnoreCase) == true
                    ? PartitionStyle.Mbr
                    : null;

            drives.Add(new UsbDriveInfo
            {
                DevicePath = path,
                PhysicalDriveNumber = null,
                DriveLetterOrMount = path,
                Name = string.IsNullOrWhiteSpace(model) ? "USB Storage Device" : model,
                VolumeLabel = dataLabel,
                DataPartitionMountPoint = dataMountPoint,
                SizeBytes = size,
                IsVentoyInstalled = isVentoy,
                InstalledVentoyVersion = isVentoy ? "Ventoy" : null,
                ExistingPartitionStyle = style
            });
        }

        return drives;
    }

    private static bool CommandExists(string command)
    {
        var pathVar = Environment.GetEnvironmentVariable("PATH") ?? "/usr/sbin:/sbin:/usr/bin:/bin";
        foreach (var dir in pathVar.Split(':', StringSplitOptions.RemoveEmptyEntries))
        {
            var full = Path.Combine(dir, command);
            if (File.Exists(full)) return true;
        }
        return false;
    }
}
