using System.Text.Json;
using Ventoy2026.Core.Models;
using Ventoy2026.Core.Services.Installation;

namespace Ventoy2026.Core.Services;

/// <summary>Reads the USB drives with the storage commands of Windows. The disk of the system is never offered.</summary>
/// <param name="runner">Runs the programs.</param>
public sealed class WindowsDriveDetector(IProcessRunner runner) : IDriveDetector
{
    // Ventoy leaves the first partition at 1 MiB and, right after it, the second one with exactly 32 MiB.
    private const string Script = """
        $ErrorActionPreference = 'Stop'
        [Console]::OutputEncoding = New-Object System.Text.UTF8Encoding $false
        $disks = Get-Disk | Where-Object { $_.BusType -eq 'USB' -and $_.Size -gt 0 -and -not $_.IsBoot -and -not $_.IsSystem }
        $result = foreach ($d in $disks) {
            $parts = @(Get-Partition -DiskNumber $d.Number -ErrorAction SilentlyContinue | Sort-Object Offset)
            $vols = @($parts | Get-Volume -ErrorAction SilentlyContinue)
            $data = $vols | Where-Object { $_.DriveLetter -and $_.FileSystemLabel -ne 'VTOYEFI' } | Select-Object -First 1
            $isVentoy = $parts.Count -ge 2 -and $parts[0].Offset -eq 1048576 -and $parts[1].Size -eq 33554432 -and $parts[1].Offset -eq ($parts[0].Offset + $parts[0].Size)
            [PSCustomObject]@{
                Number = [int]$d.Number
                HardwareId = "$($d.UniqueId)|$($d.SerialNumber)"
                FriendlyName = [string]$d.FriendlyName
                Size = [long]$d.Size
                PartitionStyle = [string]$d.PartitionStyle
                DriveLetter = if ($data) { "$($data.DriveLetter):" } else { "" }
                VolumeLabel = if ($data) { [string]$data.FileSystemLabel } else { "" }
                IsVentoy = [bool]$isVentoy
            }
        }
        ConvertTo-Json -Compress -InputObject @($result)
        """;

    /// <inheritdoc />
    public IReadOnlyList<FileSystemType> GetAvailableFileSystems() =>
        [FileSystemType.ExFat, FileSystemType.Ntfs, FileSystemType.Fat32, FileSystemType.Udf];

    /// <inheritdoc />
    public async Task<IReadOnlyList<UsbDriveInfo>> GetConnectedUsbDrivesAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var program = Path.Combine(Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe");
        var outcome = await runner.RunAsync(new ProcessRequest(program, ["-NoProfile", "-NonInteractive", "-Command", Script])).ConfigureAwait(false);
        if (outcome.ExitCode != 0)
        {
            throw new DriveDetectionException(outcome.Error.Trim());
        }

        try
        {
            using var document = JsonDocument.Parse(outcome.Output);
            return [.. document.RootElement.EnumerateArray().Where(disk => disk.ValueKind == JsonValueKind.Object).Select(ReadDisk)];
        }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException or KeyNotFoundException)
        {
            throw new DriveDetectionException(exception.Message, exception);
        }
    }

    private static UsbDriveInfo ReadDisk(JsonElement disk)
    {
        var number = disk.GetProperty("Number").GetInt32();
        var letter = ReadText(disk, "DriveLetter");
        var isVentoy = disk.GetProperty("IsVentoy").GetBoolean();
        return new UsbDriveInfo
        {
            DevicePath = $@"\\.\PhysicalDrive{number}",
            PhysicalDriveNumber = number,
            IsUsb = true,
            HardwareId = HardwareIdentity.Clean(ReadText(disk, "HardwareId")),
            DriveLetterOrMount = letter ?? $"Disk {number}",
            Name = ReadText(disk, "FriendlyName") ?? $"USB Disk {number}",
            VolumeLabel = ReadText(disk, "VolumeLabel"),
            DataPartitionMountPoint = letter is null ? null : $"{letter}\\",
            SizeBytes = disk.GetProperty("Size").GetInt64(),
            IsVentoyInstalled = isVentoy,
            ExistingPartitionStyle = ReadText(disk, "PartitionStyle")?.ToUpperInvariant() switch
            {
                "GPT" => PartitionStyle.Gpt,
                "MBR" => PartitionStyle.Mbr,
                _ => null
            }
        };
    }

    private static string? ReadText(JsonElement disk, string name)
    {
        var text = disk.GetProperty(name).GetString()?.Trim();
        return string.IsNullOrEmpty(text) ? null : text;
    }
}
