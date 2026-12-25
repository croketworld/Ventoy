using Ventoy2026.Core.Services.Installation;

namespace Ventoy2026.SimulatedCli;

/// <summary>Never runs any program. It only leaves the text files that the installer would leave.</summary>
/// <param name="folder">Folder of the simulated package.</param>
/// <param name="fails">Whether Windows stops it after deleting the partitions.</param>
internal sealed class SimulatedInstaller(string folder, bool fails) : IProcessRunner
{
    private const string FailedLog = """
        [2026/01/01 10:00:00.000] Deleting all partitions ......................... OK
        [2026/01/01 10:00:00.100] Formatting Part1 exFAT ...
        [2026/01/01 10:00:00.200] WriteFile error bRet:0 WriteSize:512 dwSize:0 ErrCode:5
        [2026/01/01 10:00:00.300] Formatting Part1 exFAT failed, write error.
        [2026/01/01 10:00:00.400] [ERROR] ######### Ventoy CLI FAILED #########

        """;

    /// <inheritdoc />
    public async Task<ProcessOutcome> RunAsync(ProcessRequest request, Action<string>? onLine = null)
    {
        await File.AppendAllTextAsync(Path.Combine(folder, "cli_log.txt"), fails ? FailedLog : string.Empty).ConfigureAwait(false);
        await File.WriteAllTextAsync(Path.Combine(folder, "cli_done.txt"), fails ? "1" : "0").ConfigureAwait(false);
        return new ProcessOutcome(fails ? 1 : 0, string.Empty, string.Empty);
    }
}
