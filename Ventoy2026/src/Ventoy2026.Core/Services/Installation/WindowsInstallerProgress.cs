using System.Globalization;

namespace Ventoy2026.Core.Services.Installation;

/// <summary>Files where the original installer for Windows writes how it goes.</summary>
/// <param name="folder">Folder where it runs.</param>
internal sealed class WindowsInstallerProgress(string folder)
{
    // The log of one run has a few KB. More than this is not read.
    private const int LongestText = 1 << 20;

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

    /// <summary>Gives the reason of the failure of this run.</summary>
    /// <returns>The failure.</returns>
    public InstallerFailure ReadFailure() => InstallerFailure.Read(Read(_log, _logStart));

    private static string? Read(string path, long start = 0)
    {
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            stream.Position = Math.Min(start, stream.Length);
            using var reader = new StreamReader(stream);
            var text = new char[LongestText];
            return new string(text, 0, reader.ReadBlock(text)).Trim();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // The installer is writing it, or it is not there yet.
            return null;
        }
    }
}
