using Ventoy2026.Core.Models;

namespace Ventoy2026.Core.Services.Installation;

/// <summary>Asks before writing when nobody knows whether a protection will stop the installer. Console and window share it.</summary>
public static class ProtectionQuestion
{
    /// <summary>Exit code when a protection stops the installer. Nothing was written.</summary>
    public const int BlockedExitCode = 10;

    /// <summary>Exit code when the answer of the user is needed. Nothing was written.</summary>
    public const int ExitCode = 11;

    /// <summary>Runs the operation and, only if it needs an answer, asks and runs it again.</summary>
    /// <param name="run">Runs the operation. It gets whether the user accepts the risk.</param>
    /// <param name="ask">Shows the reason and gives the answer.</param>
    /// <returns>The result.</returns>
    public static async Task<OperationResult> RunAsync(Func<bool, Task<OperationResult>> run, Func<string, bool> ask)
    {
        ArgumentNullException.ThrowIfNull(run);
        ArgumentNullException.ThrowIfNull(ask);
        var result = await run(false).ConfigureAwait(true);
        return result.ExitCode == ExitCode && ask(result.Message)
            ? await run(true).ConfigureAwait(true)
            : result;
    }
}
