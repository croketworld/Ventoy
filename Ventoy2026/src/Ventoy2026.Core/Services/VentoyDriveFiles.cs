using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Ventoy2026.Core.Localization;
using Ventoy2026.Core.Models;

namespace Ventoy2026.Core.Services;

/// <summary>Files on the data partition, with /ventoy/ventoy.json among them.</summary>
internal static class VentoyDriveFiles
{
    // The boot menu does not understand \u00F1: letters have to be written as they are.
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    /// <summary>Gives the folder where the data partition is, or null if it is not mounted.</summary>
    /// <param name="drive">Drive.</param>
    /// <returns>The folder.</returns>
    public static string? GetMountRoot(UsbDriveInfo drive)
    {
        ArgumentNullException.ThrowIfNull(drive);
        if (!string.IsNullOrWhiteSpace(drive.DataPartitionMountPoint))
        {
            return drive.DataPartitionMountPoint;
        }

        return drive.DriveLetterOrMount is [_, ':'] ? $"{drive.DriveLetterOrMount}\\" : null;
    }

    /// <summary>Gives the configuration file, or null if the drive is not mounted.</summary>
    /// <param name="drive">Drive.</param>
    /// <returns>The file.</returns>
    public static string? GetJsonPath(UsbDriveInfo drive) =>
        GetMountRoot(drive) is { } root ? Path.Combine(root, "ventoy", "ventoy.json") : null;

    /// <summary>Gives the real path of a file, or null if it would be outside of the folder.</summary>
    /// <param name="folder">Folder.</param>
    /// <param name="relativePath">Path inside of it.</param>
    /// <returns>The path.</returns>
    public static string? Resolve(string folder, string relativePath)
    {
        var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));
        var relative = relativePath.Replace('\\', '/').TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
        var full = Path.GetFullPath(Path.Combine(folder, relative));
        var prefix = Path.EndsInDirectorySeparator(root) ? root : root + Path.DirectorySeparatorChar;
        return full.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ? full : null;
    }

    /// <summary>Reads the configuration.</summary>
    /// <param name="path">File.</param>
    /// <param name="localization">Texts.</param>
    /// <param name="cancellationToken">Cancellation.</param>
    /// <returns>The configuration. It is empty if there is no file.</returns>
    public static async Task<JsonObject> ReadAsync(string path, LocalizationService localization, CancellationToken cancellationToken)
    {
        if (!File.Exists(path))
        {
            return [];
        }

        try
        {
            var text = await File.ReadAllTextAsync(path, cancellationToken);
            return JsonNode.Parse(text) as JsonObject ?? throw new JsonException("{ }");
        }
        catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException)
        {
            throw new VentoyConfigurationException(localization.T("config.unreadable", path, exception.Message), exception);
        }
    }

    /// <summary>Writes the configuration. The old one stays until the new one is complete.</summary>
    /// <param name="path">File.</param>
    /// <param name="root">Configuration.</param>
    /// <param name="cancellationToken">Cancellation.</param>
    /// <returns>The task.</returns>
    public static async Task WriteAsync(string path, JsonObject root, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var partial = path + ".part";
        try
        {
            await File.WriteAllTextAsync(partial, Serialize(root), cancellationToken);
            File.Move(partial, path, overwrite: true);
        }
        finally
        {
            File.Delete(partial);
        }
    }

    /// <summary>Gives the configuration as text.</summary>
    /// <param name="root">Configuration.</param>
    /// <returns>The text.</returns>
    public static string Serialize(JsonObject root) => root.ToJsonString(Options);

    /// <summary>Reads a text of the configuration.</summary>
    /// <param name="node">Value.</param>
    /// <returns>The text, or null if it is something else.</returns>
    public static string? GetText(JsonNode? node) =>
        node is JsonValue value && value.TryGetValue<string>(out var text) && !string.IsNullOrWhiteSpace(text) ? text : null;

    /// <summary>Reads a number, that Ventoy also accepts as text.</summary>
    /// <param name="node">Value.</param>
    /// <returns>The number, or null.</returns>
    public static int? GetNumber(JsonNode? node) =>
        int.TryParse(node?.ToString(), System.Globalization.CultureInfo.InvariantCulture, out var number) ? number : null;
}
