using System.ComponentModel;
using System.Diagnostics;
using System.Text.Json;
using Ventoy2026.Core.Models;

namespace Ventoy2026.Core.Services;

/// <summary>
/// Detects removable USB drives on Windows using PowerShell CIM/Storage queries
/// (no external COM/WMI packages required for net11.0 cross-compilation).
/// </summary>
public sealed class WindowsDriveDetector : IDriveDetector
{
    public IReadOnlyList<FileSystemType> GetAvailableFileSystems() =>
    [
        FileSystemType.ExFat,
        FileSystemType.Ntfs,
        FileSystemType.Fat32,
        FileSystemType.Udf
    ];

    public async Task<IReadOnlyList<UsbDriveInfo>> GetConnectedUsbDrivesAsync(CancellationToken cancellationToken = default)
    {
        const string psScript = """
            $disks = Get-Disk | Where-Object { $_.BusType -eq 'USB' -and $_.Size -gt 0 }
            $result = foreach ($d in $disks) {
                $parts = Get-Partition -DiskNumber $d.Number -ErrorAction SilentlyContinue
                $vols = $parts | Get-Volume -ErrorAction SilentlyContinue
                $dataVol = $vols | Where-Object { $_.DriveLetter -and $_.FileSystemLabel -ne 'VTOYEFI' } | Select-Object -First 1
                $efiVol = $vols | Where-Object { $_.FileSystemLabel -eq 'VTOYEFI' } | Select-Object -First 1
                $efiPart = $parts | Where-Object { $_.Size -eq 33554432 } | Select-Object -First 1
                $isVentoy = ($null -ne $efiVol) -or ($null -ne $efiPart)
                [PSCustomObject]@{
                    Number = [int]$d.Number
                    FriendlyName = [string]$d.FriendlyName
                    Size = [long]$d.Size
                    PartitionStyle = [string]$d.PartitionStyle
                    DriveLetter = if ($dataVol -and $dataVol.DriveLetter) { "$($dataVol.DriveLetter):" } else { "Disk $($d.Number)" }
                    VolumeLabel = if ($dataVol) { [string]$dataVol.FileSystemLabel } else { "" }
                    IsVentoy = [bool]$isVentoy
                }
            }
            @($result) | ConvertTo-Json -Compress
            """;

        var psi = new ProcessStartInfo
        {
            FileName = "powershell",
            ArgumentList = { "-NoProfile", "-NonInteractive", "-Command", psScript },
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

            var trimmed = stdout.Trim();
            if (trimmed == "null" || trimmed == "[]") return [];

            JsonDocument? doc = null;
            try { doc = JsonDocument.Parse(trimmed); }
            catch (JsonException) { return []; }

            using (doc)
            {
                return ParseWindowsDiskElements(doc.RootElement);
            }
        }
    }

    private static List<UsbDriveInfo> ParseWindowsDiskElements(JsonElement root)
    {
        var list = new List<UsbDriveInfo>();
        var elements = root.ValueKind == JsonValueKind.Array
            ? root.EnumerateArray().ToList()
            : [root];

        foreach (var el in elements)
        {
            if (el.ValueKind != JsonValueKind.Object) continue;

            var num = el.GetProperty("Number").GetInt32();
            var name = el.TryGetProperty("FriendlyName", out var fn) ? fn.GetString() ?? $"USB Disk {num}" : $"USB Disk {num}";
            var size = el.TryGetProperty("Size", out var sz) ? sz.GetInt64() : 0;
            var letter = el.TryGetProperty("DriveLetter", out var dl) ? dl.GetString() ?? $"Disk {num}" : $"Disk {num}";
            var label = el.TryGetProperty("VolumeLabel", out var vl) ? vl.GetString() : null;
            var isVentoy = el.TryGetProperty("IsVentoy", out var iv) && iv.GetBoolean();
            var styleRaw = el.TryGetProperty("PartitionStyle", out var ps) ? ps.GetString() : null;

            PartitionStyle? style = styleRaw?.Equals("GPT", StringComparison.OrdinalIgnoreCase) == true
                ? PartitionStyle.Gpt
                : styleRaw?.Equals("MBR", StringComparison.OrdinalIgnoreCase) == true
                    ? PartitionStyle.Mbr
                    : null;

            var mountPoint = letter.Length == 2 && letter[1] == ':'
                ? $"{letter}\\"
                : null;

            list.Add(new UsbDriveInfo
            {
                DevicePath = $@"\\.\PhysicalDrive{num}",
                PhysicalDriveNumber = num,
                DriveLetterOrMount = letter,
                Name = name.Trim(),
                VolumeLabel = string.IsNullOrWhiteSpace(label) ? null : label.Trim(),
                DataPartitionMountPoint = mountPoint,
                SizeBytes = size,
                IsVentoyInstalled = isVentoy,
                InstalledVentoyVersion = isVentoy ? "Ventoy" : null,
                ExistingPartitionStyle = style
            });
        }

        return list;
    }
}
