using Ventoy2026.Core.Models;

namespace Ventoy2026.Core.Services;

/// <summary>
/// Manages bootable image files (.iso, .wim, .img, .vhd, .vhdx, .efi) on a Ventoy USB drive
/// and persists boot menu order, aliases, default image, and timeout to /ventoy/ventoy.json.
/// </summary>
public interface IVentoyImageManager
{
    Task<IReadOnlyList<BootImageInfo>> ListImagesAsync(
        UsbDriveInfo drive,
        CancellationToken cancellationToken = default);

    Task<OperationResult> AddImageAsync(
        UsbDriveInfo drive,
        string sourceFilePath,
        string? targetSubFolder = null,
        string? menuAlias = null,
        bool dryRun = false,
        IProgress<OperationProgress>? progress = null,
        CancellationToken cancellationToken = default);

    Task<OperationResult> RemoveImageAsync(
        UsbDriveInfo drive,
        string relativeImagePath,
        bool dryRun = false,
        CancellationToken cancellationToken = default);

    Task<VentoyBootMenuConfig> LoadBootMenuConfigAsync(
        UsbDriveInfo drive,
        CancellationToken cancellationToken = default);

    Task<OperationResult> SaveBootMenuConfigAsync(
        UsbDriveInfo drive,
        VentoyBootMenuConfig config,
        bool dryRun = false,
        CancellationToken cancellationToken = default);

    string BuildVentoyJsonPreview(VentoyBootMenuConfig config);
}
