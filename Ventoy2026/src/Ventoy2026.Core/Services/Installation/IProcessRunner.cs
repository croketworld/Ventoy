namespace Ventoy2026.Core.Services.Installation;

/// <summary>Runs programs. Tests replace it, so that they never touch a disk.</summary>
public interface IProcessRunner
{
    /// <summary>Runs a program and waits until it ends.</summary>
    /// <param name="request">Program.</param>
    /// <param name="onLine">Receives each line that it writes.</param>
    /// <returns>How it ended.</returns>
    Task<ProcessOutcome> RunAsync(ProcessRequest request, Action<string>? onLine = null);
}
