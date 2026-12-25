namespace Ventoy2026.Core.Services.Installation;

/// <summary>A program to run without a shell.</summary>
/// <param name="FileName">Program.</param>
/// <param name="Arguments">Its arguments, one by one.</param>
/// <param name="WorkingDirectory">Folder where it runs.</param>
/// <param name="Input">What is written to its standard input.</param>
public sealed record ProcessRequest(string FileName, IReadOnlyList<string> Arguments, string? WorkingDirectory = null, string? Input = null)
{
    /// <summary>Gets the command as text, only to show it.</summary>
    public string Display => string.Join(' ', Arguments.Prepend(Path.GetFileName(FileName)));
}
