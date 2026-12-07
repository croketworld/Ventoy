using System.Runtime.InteropServices;
using Ventoy2026.Core.Localization;
using Ventoy2026.Core.Models;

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
        IIsoCatalogService? isoCatalog = null)
    {
        Localization = localization ?? new LocalizationService();
        DriveDetector = driveDetector ?? CreatePlatformDetector();
        Backend = backend ?? new ExistingVentoyBackend(Localization);
        ImageManager = imageManager ?? new VentoyImageManager(Localization);
        Unattended = unattended ?? new UnattendedService(Localization);
        IsoCatalog = isoCatalog ?? new IsoCatalogService(Localization, ImageManager);
    }

    public static IDriveDetector CreatePlatformDetector() =>
        RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
            ? new WindowsDriveDetector()
            : new LinuxDriveDetector();

    public Task<IReadOnlyList<UsbDriveInfo>> GetAllDrivesAsync(CancellationToken ct = default) =>
        DriveDetector.GetConnectedUsbDrivesAsync(ct);

    public async Task<IReadOnlyList<UsbDriveInfo>> GetInstalledDrivesAsync(CancellationToken ct = default)
    {
        var all = await DriveDetector.GetConnectedUsbDrivesAsync(ct);
        return all.Where(d => d.IsVentoyInstalled).ToList();
    }

    public IReadOnlyList<FileSystemType> GetAvailableFileSystems() =>
        DriveDetector.GetAvailableFileSystems();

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
