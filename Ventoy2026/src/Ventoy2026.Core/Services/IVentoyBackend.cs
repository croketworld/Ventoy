using Ventoy2026.Core.Models;

namespace Ventoy2026.Core.Services;

public interface IVentoyBackend
{
    /// <summary>Gets a value indicating whether a drive is being written right now.</summary>
    bool IsWriting { get; }

    Task<OperationResult> InstallAsync(
        InstallOptions options,
        IProgress<OperationProgress>? progress = null,
        CancellationToken cancellationToken = default);

    Task<OperationResult> UpdateAsync(
        UsbDriveInfo drive,
        bool dryRun = false,
        IProgress<OperationProgress>? progress = null,
        CancellationToken cancellationToken = default);
}
