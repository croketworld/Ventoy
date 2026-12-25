using Ventoy2026.Core.Models;

namespace Ventoy2026.Core.Services.Installation;

/// <summary>Reads whether the system can stop the installer. It never changes any protection.</summary>
public interface IWriteProtectionReader
{
    /// <summary>Reads it.</summary>
    /// <param name="installer">Full path of the installer.</param>
    /// <returns>The protection.</returns>
    Task<WriteProtection> ReadAsync(string installer);
}
