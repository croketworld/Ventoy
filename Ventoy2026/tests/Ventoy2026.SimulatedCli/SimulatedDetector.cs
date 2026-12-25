using Ventoy2026.Core.Models;
using Ventoy2026.Core.Services;

namespace Ventoy2026.SimulatedCli;

/// <summary>Never asks the system for its disks.</summary>
internal sealed class SimulatedDetector : IDriveDetector
{
    /// <inheritdoc />
    public Task<IReadOnlyList<UsbDriveInfo>> GetConnectedUsbDrivesAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<UsbDriveInfo>>([.. Scenario.All.Select(scenario => scenario.Drive)]);

    /// <inheritdoc />
    public IReadOnlyList<FileSystemType> GetAvailableFileSystems() => [FileSystemType.ExFat];
}
