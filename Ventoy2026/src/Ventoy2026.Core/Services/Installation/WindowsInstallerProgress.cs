using System.Globalization;

namespace Ventoy2026.Core.Services.Installation;

/// <summary>Files where the original installer for Windows writes how it goes.</summary>
/// <param name="folder">Folder where it runs.</param>
internal sealed class WindowsInstallerProgress(string folder)
{
    private readonly string _percent = Path.Combine(folder, "cli_percent.txt");
    private readonly string _done = Path.Combine(folder, "cli_done.txt");
    private readonly string _log = Path.Combine(folder, "cli_log.txt");
    private long _logStart;

    /// <summary>Removes the result of an earlier run, so that it is not taken for the new one.</summary>
    public void Clear()
    {
        File.Delete(_percent);
        File.Delete(_done);
        _logStart = File.Exists(_log) ? new FileInfo(_log).Length : 0;
    }

    /// <summary>Reads the percentage.</summary>
    /// <returns>The percentage, or null if it is not there.</returns>
    public int? ReadPercentage() =>
        int.TryParse(Read(_percent), NumberStyles.None, CultureInfo.InvariantCulture, out var value) ? Math.Clamp(value, 0, 99) : null;

    /// <summary>Says whether the installer wrote that everything went well.</summary>
    /// <returns>Whether it did.</returns>
    public bool Succeeded() => Read(_done) == "0";

    /// <summary>Gives the last error of this run.</summary>
    /// <returns>The error, or null.</returns>
    public string? ReadError()
    {
        var text = Read(_log, _logStart);
        var line = text?.Split('\n').LastOrDefault(candidate => candidate.Contains("[ERROR]", StringComparison.Ordinal) && !candidate.Contains("####", StringComparison.Ordinal));
        return line?[(line.IndexOf("[ERROR]", StringComparison.Ordinal) + 7)..].Trim();
    }

    private static string? Read(string path, long start = 0)
    {
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            stream.Position = Math.Min(start, stream.Length);
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd().Trim();
        }
        catch (IOException)
        {
            // The installer is writing it, or it is not there yet.
            return null;
        }
    }
}
