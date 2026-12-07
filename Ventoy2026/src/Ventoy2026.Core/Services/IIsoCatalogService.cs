using Ventoy2026.Core.Models;

namespace Ventoy2026.Core.Services;

public interface IIsoCatalogService
{
    IReadOnlyList<OfficialIsoEntry> GetCatalog(IsoCategory? category = null);
    OfficialIsoEntry? FindById(string id);

    Task<OperationResult> DownloadAndInstallAsync(
        CatalogDownloadRequest request,
        IProgress<OperationProgress>? progress = null,
        CancellationToken ct = default);

    Task<OperationResult> InstallBundledItRepairIsoAsync(
        UsbDriveInfo drive,
        bool dryRun = false,
        IProgress<OperationProgress>? progress = null,
        CancellationToken ct = default);

    Task<OperationResult> InstallBundledSupportIsoAsync(
        UsbDriveInfo drive,
        bool dryRun = false,
        IProgress<OperationProgress>? progress = null,
        CancellationToken ct = default);
}
