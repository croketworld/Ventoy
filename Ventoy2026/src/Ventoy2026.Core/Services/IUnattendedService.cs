using Ventoy2026.Core.Models;

namespace Ventoy2026.Core.Services;

/// <summary>
/// Generates unattended installation scripts (Windows autounattend.xml, Ubuntu cloud-init,
/// Debian preseed, Fedora Kickstart) and binds them via Ventoy's official "auto_install" plugin
/// in /ventoy/ventoy.json.
/// </summary>
public interface IUnattendedService
{
    string GenerateScriptContent(UnattendedProfile profile);

    Task<IReadOnlyList<UnattendedAssignment>> ListAssignmentsAsync(
        UsbDriveInfo drive,
        CancellationToken cancellationToken = default);

    Task<OperationResult> CreateAndAssignAsync(
        UsbDriveInfo drive,
        UnattendedProfile profile,
        bool dryRun = false,
        CancellationToken cancellationToken = default);

    Task<OperationResult> RemoveAssignmentAsync(
        UsbDriveInfo drive,
        string relativeImagePath,
        bool deleteScriptFile = true,
        bool dryRun = false,
        CancellationToken cancellationToken = default);
}
