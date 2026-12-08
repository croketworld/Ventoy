using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Ventoy2026.Core.Localization;
using Ventoy2026.Core.Models;

namespace Ventoy2026.Core.Services;

/// <summary>
/// Safely delegates low-level disk partitioning, GRUB2 core.img injection, and VTOYEFI
/// deployment to the existing native Ventoy installation package (Ventoy2Disk.exe on Windows,
/// Ventoy2Disk.sh / VentoyWorker.sh on Linux), adding post-install filesystem & cluster formatting
/// on Linux where VentoyWorker.sh defaults to exFAT.
/// </summary>
public sealed class ExistingVentoyBackend(LocalizationService loc) : IVentoyBackend
{
    public string ResolveVentoyInstallDirectory()
    {
        var candidates = new[]
        {
            Environment.GetEnvironmentVariable("VENTOY_HOME"),
            Path.Combine(AppContext.BaseDirectory, "INSTALL"),
            Path.Combine(Environment.CurrentDirectory, "INSTALL"),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "INSTALL"))
        };

        foreach (var path in candidates)
        {
            if (!string.IsNullOrWhiteSpace(path) && Directory.Exists(path))
            {
                return path;
            }
        }

        return Path.Combine(Environment.CurrentDirectory, "INSTALL");
    }

    public async Task<OperationResult> InstallAsync(
        InstallOptions options,
        IProgress<OperationProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (options.DryRun)
        {
            return await SimulateInstallAsync(options, progress, cancellationToken);
        }

        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            return await InstallWindowsAsync(options, progress, cancellationToken);
        }

        if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            return await InstallLinuxAsync(options, progress, cancellationToken);
        }

        return new OperationResult(false, "Unsupported operating system. Ventoy 2026 supports Windows and Linux.", exitCode: 1);
    }

    public async Task<OperationResult> UpdateAsync(
        UsbDriveInfo drive,
        bool dryRun = false,
        IProgress<OperationProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(drive);
        if (dryRun)
        {
            return await SimulateUpdateAsync(drive, progress, cancellationToken);
        }

        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            return await UpdateWindowsAsync(drive, progress, cancellationToken);
        }

        if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            return await UpdateLinuxAsync(drive, progress, cancellationToken);
        }

        return new OperationResult(false, "Unsupported operating system. Ventoy 2026 supports Windows and Linux.", exitCode: 1);
    }

    private static (string ExeName, string ExePath) ResolveWindowsVentoyExe(string installDir)
    {
        var exeName = RuntimeInformation.ProcessArchitecture switch
        {
            Architecture.Arm64 => "Ventoy2Disk_ARM64.exe",
            Architecture.Arm => "Ventoy2Disk_ARM.exe",
            Architecture.X64 => File.Exists(Path.Combine(installDir, "Ventoy2Disk_X64.exe"))
                ? "Ventoy2Disk_X64.exe"
                : "Ventoy2Disk.exe",
            _ => "Ventoy2Disk.exe"
        };
        return (exeName, Path.Combine(installDir, exeName));
    }

    private async Task<OperationResult> InstallWindowsAsync(
        InstallOptions options,
        IProgress<OperationProgress>? progress,
        CancellationToken ct)
    {
        var installDir = ResolveVentoyInstallDirectory();
        var (exeName, exePath) = ResolveWindowsVentoyExe(installDir);
        if (!File.Exists(exePath))
        {
            return new OperationResult(false, $"Native Ventoy installer not found at '{exePath}'.", exitCode: 2);
        }

        var args = BuildWindowsInstallArgs(options);
        progress?.Report(new OperationProgress(10, loc.T("progress.initializing"), exeName));

        var psi = new ProcessStartInfo
        {
            FileName = exePath,
            Arguments = args,
            WorkingDirectory = installDir,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        using var process = Process.Start(psi);
        if (process is null)
        {
            return new OperationResult(false, "Failed to launch Ventoy2Disk.exe process.", $"{exeName} {args}", 1);
        }

        var stdoutTask = process.StandardOutput.ReadToEndAsync(ct);
        var stderrTask = process.StandardError.ReadToEndAsync(ct);

        var pct = 15;
        while (!process.HasExited)
        {
            await Task.Delay(350, ct);
            pct = Math.Min(92, pct + 4);
            var stage = pct switch
            {
                < 35 => loc.T("progress.partitioning", options.PartitionStyle.ToString().ToUpperInvariant()),
                < 65 => loc.T("progress.formatting", options.FileSystem.ToString().ToUpperInvariant()),
                < 85 => loc.T("progress.writing_boot"),
                _ => loc.T("progress.syncing")
            };
            progress?.Report(new OperationProgress(pct, stage));
        }

        _ = await stdoutTask;
        var stderr = await stderrTask;
        if (process.ExitCode == 0)
        {
            progress?.Report(new OperationProgress(100, loc.T("progress.completed"), isCompleted: true));
            return new OperationResult(true, loc.T("install.success", options.TargetDrive.DriveLetterOrMount), $"{exeName} {args}", 0);
        }

        var errMsg = string.IsNullOrWhiteSpace(stderr) ? $"Ventoy2Disk exited with code {process.ExitCode}." : stderr.Trim();
        progress?.Report(new OperationProgress(pct, errMsg, isError: true));
        return new OperationResult(false, errMsg, $"{exeName} {args}", process.ExitCode);
    }

    private async Task<OperationResult> UpdateWindowsAsync(
        UsbDriveInfo drive,
        IProgress<OperationProgress>? progress,
        CancellationToken ct)
    {
        var installDir = ResolveVentoyInstallDirectory();
        var (exeName, exePath) = ResolveWindowsVentoyExe(installDir);
        if (!File.Exists(exePath))
        {
            return new OperationResult(false, $"Native Ventoy updater not found at '{exePath}'.", exitCode: 2);
        }

        var targetArg = drive.PhysicalDriveNumber.HasValue
            ? $"/PhyDrive:{drive.PhysicalDriveNumber.Value}"
            : $"/Drive:{drive.DriveLetterOrMount.TrimEnd(':')}";

        var args = $"VTOYCLI /U {targetArg}";
        progress?.Report(new OperationProgress(15, loc.T("progress.initializing")));

        var psi = new ProcessStartInfo
        {
            FileName = exePath,
            Arguments = args,
            WorkingDirectory = installDir,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        using var process = Process.Start(psi);
        if (process is null)
        {
            return new OperationResult(false, $"Failed to launch {exeName} process.", $"{exeName} {args}", 1);
        }

        var stdoutTask = process.StandardOutput.ReadToEndAsync(ct);
        var stderrTask = process.StandardError.ReadToEndAsync(ct);

        var pct = 20;
        while (!process.HasExited)
        {
            await Task.Delay(300, ct);
            pct = Math.Min(92, pct + 6);
            progress?.Report(new OperationProgress(pct, pct < 70 ? loc.T("progress.writing_boot") : loc.T("progress.syncing")));
        }

        _ = await stdoutTask;
        var stderr = await stderrTask;
        if (process.ExitCode == 0)
        {
            progress?.Report(new OperationProgress(100, loc.T("progress.completed"), isCompleted: true));
            return new OperationResult(true, loc.T("update.success", drive.DriveLetterOrMount), $"{exeName} {args}", 0);
        }

        var errMsg = string.IsNullOrWhiteSpace(stderr) ? $"{exeName} exited with code {process.ExitCode}." : stderr.Trim();
        progress?.Report(new OperationProgress(pct, errMsg, isError: true));
        return new OperationResult(false, errMsg, $"{exeName} {args}", process.ExitCode);
    }

    private async Task<OperationResult> InstallLinuxAsync(
        InstallOptions options,
        IProgress<OperationProgress>? progress,
        CancellationToken ct)
    {
        var installDir = ResolveVentoyInstallDirectory();
        var scriptPath = Path.Combine(installDir, "Ventoy2Disk.sh");
        if (!File.Exists(scriptPath))
        {
            return new OperationResult(false, $"Native Ventoy script not found at '{scriptPath}'.", exitCode: 2);
        }

        var args = BuildLinuxInstallArgs(options);
        progress?.Report(new OperationProgress(10, loc.T("progress.initializing"), "Ventoy2Disk.sh"));

        var psi = new ProcessStartInfo
        {
            FileName = "/bin/sh",
            Arguments = $"\"{scriptPath}\" {args}",
            WorkingDirectory = installDir,
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        using var process = Process.Start(psi);
        if (process is null)
        {
            return new OperationResult(false, "Failed to launch Ventoy2Disk.sh.", $"sh {scriptPath} {args}", 1);
        }

        await process.StandardInput.WriteLineAsync("y");
        await process.StandardInput.WriteLineAsync("y");
        await process.StandardInput.FlushAsync(ct);
        process.StandardInput.Close();

        var outputLines = new List<string>();
        var pct = 15;

        while (await process.StandardOutput.ReadLineAsync(ct) is { } line)
        {
            outputLines.Add(line);

            if (line.Contains("Create partitions", StringComparison.OrdinalIgnoreCase))
            {
                pct = 35;
                progress?.Report(new OperationProgress(pct, loc.T("progress.partitioning", options.PartitionStyle.ToString().ToUpperInvariant())));
            }
            else if (line.Contains("Format partition 1", StringComparison.OrdinalIgnoreCase))
            {
                pct = 55;
                progress?.Report(new OperationProgress(pct, loc.T("progress.formatting", options.FileSystem.ToString().ToUpperInvariant())));
            }
            else if (line.Contains("writing data to disk", StringComparison.OrdinalIgnoreCase))
            {
                pct = 75;
                progress?.Report(new OperationProgress(pct, loc.T("progress.writing_boot")));
            }
            else if (line.Contains("sync data", StringComparison.OrdinalIgnoreCase))
            {
                pct = 88;
                progress?.Report(new OperationProgress(pct, loc.T("progress.syncing")));
            }
        }

        var stderr = await process.StandardError.ReadToEndAsync(ct);
        await process.WaitForExitAsync(ct);

        if (process.ExitCode != 0)
        {
            var errMsg = !string.IsNullOrWhiteSpace(stderr)
                ? stderr.Trim()
                : outputLines.LastOrDefault(l => !string.IsNullOrWhiteSpace(l)) ?? $"Ventoy2Disk.sh exited with code {process.ExitCode}.";
            progress?.Report(new OperationProgress(pct, errMsg, isError: true));
            return new OperationResult(false, errMsg, $"sh Ventoy2Disk.sh {args}", process.ExitCode);
        }

        if (options.FileSystem != FileSystemType.ExFat || !options.ClusterSize.IsDefault)
        {
            progress?.Report(new OperationProgress(92, loc.T("progress.formatting", options.FileSystem.ToString().ToUpperInvariant())));
            var part1 = GetLinuxPartition1Path(options.TargetDrive.DevicePath);
            var formatRes = await FormatLinuxPartition1Async(part1, options, ct);
            if (!formatRes.Success)
            {
                progress?.Report(new OperationProgress(92, formatRes.Message, isError: true));
                return formatRes;
            }
        }

        progress?.Report(new OperationProgress(100, loc.T("progress.completed"), isCompleted: true));
        return new OperationResult(true, loc.T("install.success", options.TargetDrive.DriveLetterOrMount), $"sh Ventoy2Disk.sh {args}", 0);
    }

    private async Task<OperationResult> UpdateLinuxAsync(
        UsbDriveInfo drive,
        IProgress<OperationProgress>? progress,
        CancellationToken ct)
    {
        var installDir = ResolveVentoyInstallDirectory();
        var scriptPath = Path.Combine(installDir, "Ventoy2Disk.sh");
        if (!File.Exists(scriptPath))
        {
            return new OperationResult(false, $"Native Ventoy script not found at '{scriptPath}'.", exitCode: 2);
        }

        var args = $"-u \"{drive.DevicePath}\"";
        progress?.Report(new OperationProgress(15, loc.T("progress.initializing")));

        var psi = new ProcessStartInfo
        {
            FileName = "/bin/sh",
            Arguments = $"\"{scriptPath}\" {args}",
            WorkingDirectory = installDir,
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        using var process = Process.Start(psi);
        if (process is null)
        {
            return new OperationResult(false, "Failed to launch Ventoy2Disk.sh.", $"sh Ventoy2Disk.sh {args}", 1);
        }

        await process.StandardInput.WriteLineAsync("y");
        await process.StandardInput.FlushAsync(ct);
        process.StandardInput.Close();

        var pct = 30;
        while (await process.StandardOutput.ReadLineAsync(ct) is not null)
        {
            pct = Math.Min(92, pct + 15);
            progress?.Report(new OperationProgress(pct, pct < 75 ? loc.T("progress.writing_boot") : loc.T("progress.syncing")));
        }

        var stderr = await process.StandardError.ReadToEndAsync(ct);
        await process.WaitForExitAsync(ct);

        if (process.ExitCode == 0)
        {
            progress?.Report(new OperationProgress(100, loc.T("progress.completed"), isCompleted: true));
            return new OperationResult(true, loc.T("update.success", drive.DriveLetterOrMount), $"sh Ventoy2Disk.sh {args}", 0);
        }

        var errMsg = string.IsNullOrWhiteSpace(stderr) ? $"Ventoy2Disk.sh exited with code {process.ExitCode}." : stderr.Trim();
        progress?.Report(new OperationProgress(pct, errMsg, isError: true));
        return new OperationResult(false, errMsg, $"sh Ventoy2Disk.sh {args}", process.ExitCode);
    }

    public static string BuildWindowsInstallArgs(InstallOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var parts = new List<string> { "VTOYCLI", "/I" };

        if (options.TargetDrive.PhysicalDriveNumber.HasValue)
        {
            parts.Add($"/PhyDrive:{options.TargetDrive.PhysicalDriveNumber.Value}");
        }
        else
        {
            parts.Add($"/Drive:{options.TargetDrive.DriveLetterOrMount.TrimEnd(':')}");
        }

        if (options.PartitionStyle == PartitionStyle.Gpt)
        {
            parts.Add("/GPT");
        }

        if (options.ReservedSpaceMb > 0)
        {
            parts.Add($"/R:{options.ReservedSpaceMb}");
        }

        if (!options.AlignPartition4Kb)
        {
            parts.Add("/No4K");
        }

        if (!options.SecureBootSupport)
        {
            parts.Add("/NoSB");
        }

        var fsToken = options.FileSystem switch
        {
            FileSystemType.Ntfs => "NTFS",
            FileSystemType.Fat32 => "FAT32",
            FileSystemType.Udf => "UDF",
            _ => "EXFAT"
        };
        parts.Add($"/FS:{fsToken}");

        if (!options.ClusterSize.IsDefault && options.ClusterSize.SizeInBytes.HasValue)
        {
            parts.Add($"/ClusterSize:{options.ClusterSize.SizeInBytes.Value}");
        }

        return string.Join(' ', parts);
    }

    public static string BuildLinuxInstallArgs(InstallOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var parts = new List<string> { "-I" };
        if (options.PartitionStyle == PartitionStyle.Gpt) parts.Add("-g");
        if (options.ReservedSpaceMb > 0) parts.Add($"-r {options.ReservedSpaceMb}");
        parts.Add(options.SecureBootSupport ? "-s" : "-S");
        if (!string.IsNullOrWhiteSpace(options.VolumeLabel)) parts.Add($"-L \"{options.VolumeLabel}\"");
        parts.Add($"\"{options.TargetDrive.DevicePath}\"");
        return string.Join(' ', parts);
    }

    private static string GetLinuxPartition1Path(string diskPath)
    {
        if (diskPath.Contains("nvme", StringComparison.OrdinalIgnoreCase) ||
            diskPath.Contains("mmcblk", StringComparison.OrdinalIgnoreCase) ||
            diskPath.Contains("loop", StringComparison.OrdinalIgnoreCase))
        {
            return $"{diskPath}p1";
        }
        return $"{diskPath}1";
    }

    private static async Task<OperationResult> FormatLinuxPartition1Async(string part1, InstallOptions options, CancellationToken ct)
    {
        var label = string.IsNullOrWhiteSpace(options.VolumeLabel) ? "Ventoy" : options.VolumeLabel;
        var (tool, args) = options.FileSystem switch
        {
            FileSystemType.ExFat => ("mkfs.exfat", options.ClusterSize.SizeInBytes.HasValue
                ? $"-L \"{label}\" -c {options.ClusterSize.SizeInBytes.Value} \"{part1}\""
                : $"-L \"{label}\" \"{part1}\""),
            FileSystemType.Ntfs => ("mkfs.ntfs", options.ClusterSize.SizeInBytes.HasValue
                ? $"-Q -L \"{label}\" -c {options.ClusterSize.SizeInBytes.Value} \"{part1}\""
                : $"-Q -L \"{label}\" \"{part1}\""),
            FileSystemType.Fat32 => ("mkfs.vfat", options.ClusterSize.SizeInBytes.HasValue
                ? $"-F 32 -n \"{label}\" -s {Math.Max(1, options.ClusterSize.SizeInBytes.Value / 512)} \"{part1}\""
                : $"-F 32 -n \"{label}\" \"{part1}\""),
            FileSystemType.Udf => ("mkudffs", $"--label=\"{label}\" \"{part1}\""),
            FileSystemType.Ext4 => ("mkfs.ext4", $"-F -L \"{label}\" \"{part1}\""),
            FileSystemType.Ext3 => ("mkfs.ext3", $"-F -L \"{label}\" \"{part1}\""),
            FileSystemType.Ext2 => ("mkfs.ext2", $"-F -L \"{label}\" \"{part1}\""),
            FileSystemType.Btrfs => ("mkfs.btrfs", $"-f -L \"{label}\" \"{part1}\""),
            FileSystemType.Xfs => ("mkfs.xfs", $"-f -L \"{label}\" \"{part1}\""),
            _ => ("mkfs.exfat", $"-L \"{label}\" \"{part1}\"")
        };

        var psi = new ProcessStartInfo
        {
            FileName = tool,
            Arguments = args,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        Process? proc = null;
        string? startErr = null;
        try { proc = Process.Start(psi); }
        catch (Win32Exception ex) { startErr = ex.Message; }
        catch (InvalidOperationException ex) { startErr = ex.Message; }

        if (startErr is not null) return new OperationResult(false, $"Could not execute {tool}: {startErr}", $"{tool} {args}", 1);
        if (proc is null) return new OperationResult(false, $"Failed to start {tool}.", $"{tool} {args}", 1);

        using (proc)
        {
            var err = await proc.StandardError.ReadToEndAsync(ct);
            await proc.WaitForExitAsync(ct);
            return proc.ExitCode == 0
                ? new OperationResult(true, "Formatted partition 1.", $"{tool} {args}", 0)
                : new OperationResult(false, $"{tool} failed: {err.Trim()}", $"{tool} {args}", proc.ExitCode);
        }
    }

    private async Task<OperationResult> SimulateInstallAsync(
        InstallOptions options,
        IProgress<OperationProgress>? progress,
        CancellationToken ct)
    {
        var cmd = RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
            ? $"Ventoy2Disk.exe {BuildWindowsInstallArgs(options)}"
            : $"sh Ventoy2Disk.sh {BuildLinuxInstallArgs(options)}";

        var stages = new (int Pct, string Key, object[] Args)[]
        {
            (10, "progress.initializing", []),
            (25, "progress.unmounting", []),
            (45, "progress.partitioning", [options.PartitionStyle.ToString().ToUpperInvariant()]),
            (68, "progress.formatting", [options.FileSystem.ToString().ToUpperInvariant()]),
            (84, "progress.writing_boot", []),
            (94, "progress.aligning", []),
            (98, "progress.syncing", []),
            (100, "progress.completed", [])
        };

        foreach (var (pct, key, args) in stages)
        {
            progress?.Report(new OperationProgress(pct, loc.T(key, args), isCompleted: pct == 100));
            if (pct < 100) await Task.Delay(240, ct);
        }

        return new OperationResult(true, $"[DRY-RUN] {loc.T("install.success", options.TargetDrive.DriveLetterOrMount)}", cmd, 0);
    }

    private async Task<OperationResult> SimulateUpdateAsync(
        UsbDriveInfo drive,
        IProgress<OperationProgress>? progress,
        CancellationToken ct)
    {
        var cmd = RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
            ? $"Ventoy2Disk.exe VTOYCLI /U /Drive:{drive.DriveLetterOrMount.TrimEnd(':')}"
            : $"sh Ventoy2Disk.sh -u \"{drive.DevicePath}\"";

        var stages = new (int Pct, string Key)[]
        {
            (15, "progress.initializing"),
            (40, "progress.unmounting"),
            (72, "progress.writing_boot"),
            (92, "progress.syncing"),
            (100, "progress.completed")
        };

        foreach (var (pct, key) in stages)
        {
            progress?.Report(new OperationProgress(pct, loc.T(key), isCompleted: pct == 100));
            if (pct < 100) await Task.Delay(220, ct);
        }

        return new OperationResult(true, $"[DRY-RUN] {loc.T("update.success", drive.DriveLetterOrMount)}", cmd, 0);
    }
}
