using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Ventoy2026.Core.Localization;
using Ventoy2026.Core.Models;
using Ventoy2026.Core.Services.Installation;

namespace Ventoy2026.Core.Services;

/// <summary>
/// Installs and updates with the official release of Ventoy (Ventoy2Disk.exe in Windows, Ventoy2Disk.sh in Linux).
/// Everything is checked before starting it. Once it writes, it is never stopped: the drive would be left broken.
/// </summary>
/// <param name="loc">Texts.</param>
/// <param name="detector">Drives, read again just before writing.</param>
/// <param name="runner">Runs the programs.</param>
/// <param name="package">Release of Ventoy.</param>
/// <param name="isWindows">Whether the system is Windows.</param>
/// <param name="toolExists">Says whether a program of Linux is installed.</param>
/// <param name="protection">Reads the protections of Windows. Without it, they count as unknown.</param>
public sealed partial class ExistingVentoyBackend(
    LocalizationService loc,
    IDriveDetector detector,
    IProcessRunner runner,
    VentoyPackage package,
    bool isWindows,
    Func<string, bool> toolExists,
    IWriteProtectionReader? protection = null) : IVentoyBackend
{
    private static readonly string[] LinuxWritingStages = ["Create partitions", "Format partition", "writing data to disk"];

    private const int AccessDenied = 5;
    private const int ElevationRequired = 740;
    private int _writing;

    /// <inheritdoc />
    public bool IsWriting => Volatile.Read(ref _writing) != 0;

    /// <inheritdoc />
    public bool IsProtectionRiskAccepted { get; set; }

    /// <inheritdoc />
    public async Task<OperationResult> InstallAsync(
        InstallOptions options,
        IProgress<OperationProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (InstallerLimits.FindProblem(options, isWindows) is { } problem)
        {
            return OperationResult.Fail(loc.T(problem));
        }

        var format = isWindows ? null : InstallerLimits.CreateFormatRequest(options, InstallerLimits.GetFirstPartition(options.TargetDrive.DevicePath));
        var request = CreateRequest(isWindows ? BuildWindowsInstallArgs(options) : BuildLinuxInstallArgs(options), "y\ny\n");
        if (options.DryRun)
        {
            return Preview(progress, loc.T("install.success", options.TargetDrive.DriveLetterOrMount), request, format);
        }

        if (format is not null && !toolExists(format.FileName))
        {
            return OperationResult.Fail(loc.T("install.missing_tool", format.FileName));
        }

        if (await FindObstacleAsync(options.TargetDrive, mustHaveVentoy: false, progress, cancellationToken).ConfigureAwait(false) is { } obstacle)
        {
            return obstacle;
        }

        return await WriteAsync(request, format, loc.T("install.success", options.TargetDrive.DriveLetterOrMount), "failure.no_partitions", progress).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<OperationResult> UpdateAsync(
        UsbDriveInfo drive,
        bool dryRun = false,
        IProgress<OperationProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(drive);
        var request = CreateRequest(isWindows ? ["VTOYCLI", "/U", GetWindowsTarget(drive)] : ["-u", drive.DevicePath], "y\n");
        var success = loc.T("update.success", drive.DriveLetterOrMount);
        if (dryRun)
        {
            return Preview(progress, success, request, format: null);
        }

        return await FindObstacleAsync(drive, mustHaveVentoy: true, progress, cancellationToken).ConfigureAwait(false)
            ?? await WriteAsync(request, format: null, success, "failure.update_unfinished", progress).ConfigureAwait(false);
    }

    /// <summary>Gives the arguments of the installer for Windows.</summary>
    /// <param name="options">What the user wants.</param>
    /// <returns>The arguments.</returns>
    public static IReadOnlyList<string> BuildWindowsInstallArgs(InstallOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        List<string> arguments = ["VTOYCLI", "/I", GetWindowsTarget(options.TargetDrive)];
        if (options.PartitionStyle == PartitionStyle.Gpt)
        {
            arguments.Add("/GPT");
        }

        if (options.ReservedSpaceMb > 0)
        {
            arguments.Add($"/R:{options.ReservedSpaceMb}");
        }

        if (!options.SecureBootSupport)
        {
            arguments.Add("/NoSB");
        }

        arguments.Add($"/FS:{options.FileSystem.ToString().ToUpperInvariant()}");
        return arguments;
    }

    /// <summary>Gives the arguments of the script for Linux.</summary>
    /// <param name="options">What the user wants.</param>
    /// <returns>The arguments.</returns>
    public static IReadOnlyList<string> BuildLinuxInstallArgs(InstallOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        List<string> arguments = ["-I"];
        if (options.PartitionStyle == PartitionStyle.Gpt)
        {
            arguments.Add("-g");
        }

        if (options.ReservedSpaceMb > 0)
        {
            arguments.AddRange(["-r", $"{options.ReservedSpaceMb}"]);
        }

        arguments.AddRange([options.SecureBootSupport ? "-s" : "-S", "-L", options.VolumeLabel, options.TargetDrive.DevicePath]);
        return arguments;
    }

    private static string GetWindowsTarget(UsbDriveInfo drive) =>
        drive.PhysicalDriveNumber is { } number
            ? $"/PhyDrive:{number}"
            : throw new ArgumentException("The drive has no disk number.", nameof(drive));

    private ProcessRequest CreateRequest(IReadOnlyList<string> arguments, string answers) => isWindows
        ? new(package.FindWindowsInstaller(RuntimeInformation.OSArchitecture) ?? "Ventoy2Disk.exe", arguments, package.Folder)
        : new("/bin/sh", [package.LinuxScript, .. arguments], package.Folder, answers);

    /// <summary>Looks for a reason not to write: an incomplete package, or a drive that is no longer the chosen one.</summary>
    private async Task<OperationResult?> FindObstacleAsync(UsbDriveInfo chosen, bool mustHaveVentoy, IProgress<OperationProgress>? progress, CancellationToken cancellationToken)
    {
        var installer = isWindows ? package.FindWindowsInstaller(RuntimeInformation.OSArchitecture) : package.LinuxScript;
        var missing = package.MissingFile ?? (installer is null || !File.Exists(installer) ? "Ventoy2Disk" : null);
        if (missing is not null)
        {
            return OperationResult.Fail(loc.T(package.Menu == BootMenu.CroketWorld ? "install.croket_menu_incomplete" : "install.package_incomplete", package.Folder, missing), 2);
        }

        var drives = await detector.GetConnectedUsbDrivesAsync(cancellationToken).ConfigureAwait(false);
        var current = drives.FirstOrDefault(drive => drive.DevicePath == chosen.DevicePath);
        if (current is null || !current.IsSameDevice(chosen))
        {
            return OperationResult.Fail(loc.T("drive.changed", chosen.DriveLetterOrMount), 2);
        }

        cancellationToken.ThrowIfCancellationRequested();
        if (mustHaveVentoy && !current.IsVentoyInstalled)
        {
            return OperationResult.Fail(loc.T("drive.none_installed"), 2);
        }

        var obstacle = isWindows ? await FindProtectionAsync(installer!, progress).ConfigureAwait(false) : null;
        cancellationToken.ThrowIfCancellationRequested();
        return obstacle;
    }

    /// <summary>Looks for a protection that would stop the installer after it has deleted the partitions.</summary>
    private async Task<OperationResult?> FindProtectionAsync(string installer, IProgress<OperationProgress>? progress)
    {
        var found = protection is null
            ? new WriteProtection(WriteProtectionState.Unknown)
            : await protection.ReadAsync(installer).ConfigureAwait(false);
        switch (found.State)
        {
            case WriteProtectionState.Blocks:
                return OperationResult.Fail($"{loc.T("protection.blocks")}\n\n{loc.T("protection.how_to_allow", installer)}", ProtectionQuestion.BlockedExitCode);
            case WriteProtectionState.Unknown when !IsProtectionRiskAccepted:
                return OperationResult.Fail(loc.T("protection.unknown"), ProtectionQuestion.ExitCode);
            case WriteProtectionState.OtherAntivirus when !IsProtectionRiskAccepted:
                return OperationResult.Fail(loc.T("protection.other_antivirus", found.Product ?? string.Empty), ProtectionQuestion.ExitCode);
            case WriteProtectionState.Audit:
                progress?.Report(new OperationProgress(0, loc.T("protection.audit")));
                return null;
            default:
                return null;
        }
    }

    private async Task<OperationResult> WriteAsync(ProcessRequest request, ProcessRequest? format, string success, string unfinished, IProgress<OperationProgress>? progress)
    {
        progress?.Report(new OperationProgress(1, loc.T("progress.initializing")));
        Interlocked.Increment(ref _writing);
        try
        {
            var error = isWindows
                ? await RunWindowsAsync(request, unfinished, progress).ConfigureAwait(false)
                : await RunLinuxAsync(request, format, unfinished, progress).ConfigureAwait(false);
            if (error is not null)
            {
                progress?.Report(new OperationProgress(100, error.Split('\n')[0], isError: true));
                return OperationResult.Fail(error, commandExecuted: request.Display);
            }
        }
        finally
        {
            Interlocked.Decrement(ref _writing);
        }

        progress?.Report(new OperationProgress(100, loc.T("progress.completed"), isCompleted: true));
        return OperationResult.Ok(success, request.Display);
    }

    /// <summary>Runs the installer for Windows. The result is in a file, not in what it writes.</summary>
    private async Task<string?> RunWindowsAsync(ProcessRequest request, string unfinished, IProgress<OperationProgress>? progress)
    {
        var files = new WindowsInstallerProgress(package.Folder);
        try
        {
            files.Clear();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return exception.Message;
        }

        var running = runner.RunAsync(request);
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(300));
        while (await Task.WhenAny(running, timer.WaitForNextTickAsync().AsTask()).ConfigureAwait(false) != running)
        {
            if (files.ReadPercentage() is { } percentage)
            {
                progress?.Report(new OperationProgress(percentage, loc.T("progress.writing")));
            }
        }

        var outcome = await running.ConfigureAwait(false);
        if (outcome.StartError is AccessDenied or ElevationRequired)
        {
            return loc.T("install.needs_admin");
        }

        if (outcome.StartError is not null)
        {
            return FirstText(PlainText.Clean(outcome.Error), loc.T("install.exit_code", outcome.ExitCode));
        }

        return files.Succeeded() ? null : Explain(files.ReadFailure(), outcome, request.FileName, unfinished);
    }

    /// <summary>Says why it failed, how to solve it and how the drive may be now.</summary>
    private string Explain(InstallerFailure failure, ProcessOutcome outcome, string installer, string unfinished)
    {
        var reason = failure.Reason is null
            ? FirstText(failure.Detail, PlainText.Clean(outcome.Error), loc.T("install.exit_code", outcome.ExitCode))
            : loc.T(failure.Reason, failure.ErrorCode ?? 0);
        var solution = failure.ErrorCode == InstallerFailure.AccessDenied ? loc.T("protection.how_to_allow", installer) : null;
        var drive = failure.MayHaveChangedDrive ? loc.T(unfinished) : null;
        return string.Join("\n\n", new[] { reason, solution, drive }.Where(text => text is not null));
    }

    private async Task<string?> RunLinuxAsync(ProcessRequest request, ProcessRequest? format, string unfinished, IProgress<OperationProgress>? progress)
    {
        var outcome = await runner.RunAsync(request, line => ReportLinux(line, progress)).ConfigureAwait(false);

        // The script can end with 0 without finishing, so its last message is needed too.
        if (outcome.ExitCode != 0 || !outcome.Output.Contains("successfully finished", StringComparison.Ordinal))
        {
            var lines = TerminalColour().Replace(outcome.Output, string.Empty).Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            var reason = FirstText(outcome.Error, lines.LastOrDefault(), loc.T("install.exit_code", outcome.ExitCode));
            return HasLinuxStarted(outcome.Output) ? $"{reason}\n\n{loc.T(unfinished)}" : reason;
        }

        if (format is null)
        {
            return null;
        }

        progress?.Report(new OperationProgress(92, loc.T("progress.formatting", format.FileName)));
        var formatted = await runner.RunAsync(format).ConfigureAwait(false);
        return formatted.ExitCode == 0
            ? null
            : loc.T("install.format_failed", format.FileName, FirstText(formatted.Error, loc.T("install.exit_code", formatted.ExitCode)));
    }

    private static bool HasLinuxStarted(string output) =>
        LinuxWritingStages.Any(stage => output.Contains(stage, StringComparison.OrdinalIgnoreCase));

    private void ReportLinux(string line, IProgress<OperationProgress>? progress)
    {
        (string Text, int Percentage, string Key)[] stages =
        [
            ("Create partitions", 20, "progress.partitions"),
            ("Format partition 1", 40, "progress.data_partition"),
            ("writing data to disk", 60, "progress.writing_boot"),
            ("sync data", 80, "progress.syncing")
        ];
        foreach (var (text, percentage, key) in stages)
        {
            if (line.Contains(text, StringComparison.OrdinalIgnoreCase))
            {
                progress?.Report(new OperationProgress(percentage, loc.T(key)));
            }
        }
    }

    /// <summary>Says what would be run. It neither waits nor invents a progress.</summary>
    private OperationResult Preview(IProgress<OperationProgress>? progress, string success, ProcessRequest request, ProcessRequest? format)
    {
        progress?.Report(new OperationProgress(100, loc.T("progress.completed"), isCompleted: true));
        var command = format is null ? request.Display : $"{request.Display} && {format.Display}";
        return OperationResult.Ok($"[DRY-RUN] {success}", command);
    }

    private static string FirstText(params string?[] texts) => texts.First(text => !string.IsNullOrWhiteSpace(text))!.Trim();

    [GeneratedRegex(@"\x1B\[[0-9;]*m|\\033\[[0-9;]*m")]
    private static partial Regex TerminalColour();
}
