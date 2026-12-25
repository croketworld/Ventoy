using Ventoy2026.Core.Localization;
using Ventoy2026.Core.Models;
using Ventoy2026.Core.Services.Installation;

namespace Ventoy2026.Core.Services;

/// <summary>
/// High-level facade coordinating drive discovery, installation, and updates.
/// Designed to extend cleanly in Phase 2 (ISO images & boot order),
/// Phase 3 (WinForms CLI bridge), and Phase 4 (unattended install templates).
/// </summary>
public sealed class VentoyOrchestrator
{
    public LocalizationService Localization { get; }
    public IDriveDetector DriveDetector { get; }
    public IVentoyBackend Backend { get; }
    public IVentoyImageManager ImageManager { get; }
    public IUnattendedService Unattended { get; }
    public IIsoCatalogService IsoCatalog { get; }

    public VentoyOrchestrator(
        LocalizationService? localization = null,
        IDriveDetector? driveDetector = null,
        IVentoyBackend? backend = null,
        IVentoyImageManager? imageManager = null,
        IUnattendedService? unattended = null,
        IIsoCatalogService? isoCatalog = null,
        BootMenu bootMenu = BootMenu.Official)
    {
        Localization = localization ?? new LocalizationService();
        DriveDetector = driveDetector ?? CreatePlatformDetector();
        var runner = new ProcessRunner();
        Backend = backend ?? new ExistingVentoyBackend(
            Localization,
            DriveDetector,
            runner,
            VentoyPackage.Find(Environment.GetEnvironmentVariable("VENTOY_HOME"), AppContext.BaseDirectory, bootMenu),
            OperatingSystem.IsWindows(),
            LinuxDriveDetector.IsInstalled,
            new WindowsWriteProtectionReader(runner));
        ImageManager = imageManager ?? new VentoyImageManager(Localization);
        Unattended = unattended ?? new UnattendedService(Localization);
        IsoCatalog = isoCatalog ?? new IsoCatalogService(Localization, ImageManager);
    }

    public static IDriveDetector CreatePlatformDetector() =>
        OperatingSystem.IsWindows()
            ? new WindowsDriveDetector(new ProcessRunner())
            : new LinuxDriveDetector(new ProcessRunner(), LinuxDriveDetector.IsInstalled);

    public Task<IReadOnlyList<UsbDriveInfo>> GetAllDrivesAsync(CancellationToken ct = default) =>
        DriveDetector.GetConnectedUsbDrivesAsync(ct);

    public async Task<IReadOnlyList<UsbDriveInfo>> GetInstalledDrivesAsync(CancellationToken ct = default)
    {
        var all = await DriveDetector.GetConnectedUsbDrivesAsync(ct);
        return all.Where(d => d.IsVentoyInstalled).ToList();
    }

    public IReadOnlyList<FileSystemType> GetAvailableFileSystems() =>
        DriveDetector.GetAvailableFileSystems();

    /// <summary>Gives the cluster sizes that can be applied in this system.</summary>
    /// <param name="fileSystem">File system.</param>
    /// <returns>The sizes.</returns>
    public static IReadOnlyList<ClusterSizeOption> GetClusterSizes(FileSystemType fileSystem) =>
        InstallerLimits.GetClusterSizes(fileSystem, OperatingSystem.IsWindows());

    /// <summary>Runs an operation that writes and asks first if a protection may stop it.</summary>
    /// <param name="run">Runs the operation.</param>
    /// <param name="ask">Shows the reason and gives the answer.</param>
    /// <returns>The result.</returns>
    public Task<OperationResult> RunProtectedAsync(Func<Task<OperationResult>> run, Func<string, bool> ask)
    {
        ArgumentNullException.ThrowIfNull(run);
        return ProtectionQuestion.RunAsync(
            async isAccepted =>
            {
                Backend.IsProtectionRiskAccepted = isAccepted;
                try
                {
                    return await run().ConfigureAwait(false);
                }
                finally
                {
                    Backend.IsProtectionRiskAccepted = false;
                }
            },
            ask);
    }

    public Task<OperationResult> InstallAsync(
        InstallOptions options,
        IProgress<OperationProgress>? progress = null,
        CancellationToken ct = default) =>
        Backend.InstallAsync(options, progress, ct);

    public Task<OperationResult> UpdateAsync(
        UsbDriveInfo drive,
        bool dryRun = false,
        IProgress<OperationProgress>? progress = null,
        CancellationToken ct = default) =>
        Backend.UpdateAsync(drive, dryRun, progress, ct);

    public Task<IReadOnlyList<BootImageInfo>> ListImagesAsync(
        UsbDriveInfo drive,
        CancellationToken ct = default) =>
        ImageManager.ListImagesAsync(drive, ct);

    public Task<OperationResult> AddImageAsync(
        UsbDriveInfo drive,
        string sourceFilePath,
        string? targetSubFolder = null,
        string? alias = null,
        bool dryRun = false,
        IProgress<OperationProgress>? progress = null,
        CancellationToken ct = default) =>
        ImageManager.AddImageAsync(drive, sourceFilePath, targetSubFolder, alias, dryRun, progress, ct);

    public Task<OperationResult> RemoveImageAsync(
        UsbDriveInfo drive,
        string relativeImagePath,
        bool dryRun = false,
        CancellationToken ct = default) =>
        ImageManager.RemoveImageAsync(drive, relativeImagePath, dryRun, ct);

    public Task<VentoyBootMenuConfig> LoadBootMenuConfigAsync(
        UsbDriveInfo drive,
        CancellationToken ct = default) =>
        ImageManager.LoadBootMenuConfigAsync(drive, ct);

    public Task<OperationResult> SaveBootMenuConfigAsync(
        UsbDriveInfo drive,
        VentoyBootMenuConfig config,
        bool dryRun = false,
        CancellationToken ct = default) =>
        ImageManager.SaveBootMenuConfigAsync(drive, config, dryRun, ct);

    public string BuildVentoyJsonPreview(VentoyBootMenuConfig config) =>
        ImageManager.BuildVentoyJsonPreview(config);

    public string GenerateUnattendedScript(UnattendedProfile profile) =>
        Unattended.GenerateScriptContent(profile);

    public Task<IReadOnlyList<UnattendedAssignment>> ListUnattendedAsync(
        UsbDriveInfo drive,
        CancellationToken ct = default) =>
        Unattended.ListAssignmentsAsync(drive, ct);

    public Task<OperationResult> CreateUnattendedAsync(
        UsbDriveInfo drive,
        UnattendedProfile profile,
        bool dryRun = false,
        CancellationToken ct = default) =>
        Unattended.CreateAndAssignAsync(drive, profile, dryRun, ct);

    public Task<OperationResult> RemoveUnattendedAsync(
        UsbDriveInfo drive,
        string relativeImagePath,
        bool deleteScriptFile = true,
        bool dryRun = false,
        CancellationToken ct = default) =>
        Unattended.RemoveAssignmentAsync(drive, relativeImagePath, deleteScriptFile, dryRun, ct);
}
