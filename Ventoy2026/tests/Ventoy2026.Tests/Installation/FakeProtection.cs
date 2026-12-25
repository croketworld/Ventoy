using Ventoy2026.Core.Models;
using Ventoy2026.Core.Services.Installation;

namespace Ventoy2026.Tests.Installation;

/// <summary>Never asks the system.</summary>
internal sealed class FakeProtection(WriteProtection answer) : IWriteProtectionReader
{
    public Task<WriteProtection> ReadAsync(string installer) => Task.FromResult(answer);
}
