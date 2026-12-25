using Ventoy2026.Core.Models;
using Ventoy2026.Core.Services.Installation;

namespace Ventoy2026.SimulatedCli;

/// <summary>Never asks Windows.</summary>
/// <param name="answer">What it says.</param>
internal sealed class SimulatedProtection(WriteProtection answer) : IWriteProtectionReader
{
    /// <inheritdoc />
    public Task<WriteProtection> ReadAsync(string installer) => Task.FromResult(answer);
}
