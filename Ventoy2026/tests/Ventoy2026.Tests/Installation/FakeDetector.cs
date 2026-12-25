using Ventoy2026.Core.Models;
using Ventoy2026.Core.Services;

namespace Ventoy2026.Tests.Installation;

/// <summary>Drives that do not exist.</summary>
internal sealed class FakeDetector(params UsbDriveInfo[] drives) : IDriveDetector
{
    public IReadOnlyList<UsbDriveInfo> Drives { get; set; } = drives;

    public Exception? Failure { get; set; }

    public Task<IReadOnlyList<UsbDriveInfo>> GetConnectedUsbDrivesAsync(CancellationToken cancellationToken = default) =>
        Failure is null ? Task.FromResult(Drives) : Task.FromException<IReadOnlyList<UsbDriveInfo>>(Failure);

    public IReadOnlyList<FileSystemType> GetAvailableFileSystems() => [FileSystemType.ExFat];
}
