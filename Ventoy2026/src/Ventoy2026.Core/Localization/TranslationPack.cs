using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Ventoy2026.Core.Localization;

public enum TranslationPackFormat
{
    BuiltIn,
    Json,
    CrkwTranslation
}

public sealed record TranslationPack(
    string LocaleCode,
    string DisplayName,
    string Author,
    string Version,
    string FallbackLocale,
    TranslationPackFormat Format,
    string? SourceFilePath,
    IReadOnlyDictionary<string, string> Strings
);

/// <summary>
/// Phase 5B Extensible Translation Pack loader supporting both standard .json packs
/// and native CroketWorld .crkwtranslation container files.
/// </summary>
public static class TranslationLoader
{
    private const string CrkwHeader = "# CRKWTRANSLATION v1";
    private static readonly JsonSerializerOptions IndentedJsonOptions = new() { WriteIndented = true };

    /// <summary>Gives the folder of the user for the language packs that are imported.</summary>
    /// <returns>The folder.</returns>
    public static string GetDefaultTranslationsDirectory() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Ventoy2026", "translations");

    public static IReadOnlyList<TranslationPack> DiscoverPacks(string? directory = null)
    {
        if (directory is null)
        {
            // The packs of the user replace the ones that come with the program.
            return [.. DiscoverPacks(Path.Combine(AppContext.BaseDirectory, "translations")), .. DiscoverPacks(GetDefaultTranslationsDirectory())];
        }

        var dir = directory;
        if (!Directory.Exists(dir))
            return [];

        var packs = new List<TranslationPack>();
        foreach (var file in Directory.EnumerateFiles(dir, "*.*", SearchOption.TopDirectoryOnly)
                     .OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
        {
            var ext = Path.GetExtension(file).ToUpperInvariant();
            if (ext is not (".JSON" or ".CRKWTRANSLATION"))
                continue;

            TranslationPack? pack = null;
            try { pack = LoadFromFile(file); }
            catch (IOException) { /* Skip unreadable community pack */ }
            catch (JsonException) { /* Skip malformed JSON community pack */ }
            catch (UnauthorizedAccessException) { /* Skip inaccessible community pack */ }

            if (pack is not null)
                packs.Add(pack);
        }

        return packs;
    }

    public static TranslationPack? LoadFromFile(string filePath)
    {
        if (!File.Exists(filePath))
            return null;

        var content = File.ReadAllText(filePath, Encoding.UTF8);
        var ext = Path.GetExtension(filePath).ToUpperInvariant();
        var fileLocale = Path.GetFileNameWithoutExtension(filePath);

        return ext == ".CRKWTRANSLATION"
            ? ParseCrkwTranslation(content, filePath, fileLocale)
            : ParseJsonPack(content, filePath, fileLocale);
    }

    public static TranslationPack ParseCrkwTranslation(string content, string? sourcePath = null, string? defaultLocale = null)
    {
        ArgumentNullException.ThrowIfNull(content);
        var trimmed = content.TrimStart();
        if (trimmed.StartsWith('{', StringComparison.Ordinal))
        {
            var jsonPack = ParseJsonPack(trimmed, sourcePath, defaultLocale);
            return jsonPack with { Format = TranslationPackFormat.CrkwTranslation };
        }

        string locale = defaultLocale ?? "custom";
        string displayName = locale;
        string author = "CroketWorld Community";
        string version = "1.0.0";
        string fallback = "en-GB";
        var dict = new Dictionary<string, string>(StringComparer.Ordinal);
        bool inBody = false;

        foreach (var rawLine in content.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n'))
        {
            var line = rawLine.Trim();
            if (string.IsNullOrEmpty(line) || line.StartsWith('#', StringComparison.Ordinal))
                continue;

            if (line == "---")
            {
                inBody = true;
                continue;
            }

            if (!inBody && line.StartsWith('@', StringComparison.Ordinal))
            {
                var colon = line.IndexOf(':', StringComparison.Ordinal);
                if (colon > 1)
                {
                    var metaKey = line[1..colon].Trim().ToUpperInvariant();
                    var metaVal = line[(colon + 1)..].Trim();
                    switch (metaKey)
                    {
                        case "LOCALE": locale = metaVal; break;
                        case "NAME": displayName = metaVal; break;
                        case "AUTHOR": author = metaVal; break;
                        case "VERSION": version = metaVal; break;
                        case "FALLBACK": fallback = metaVal; break;
                    }
                }
                continue;
            }

            var eq = line.IndexOf('=', StringComparison.Ordinal);
            if (eq > 0)
            {
                var key = line[..eq].Trim();
                var val = line[(eq + 1)..].Trim().Replace("\\n", "\n", StringComparison.Ordinal);
                if (!string.IsNullOrEmpty(key))
                    dict[key] = val;
            }
        }

        return new TranslationPack(
            LocaleCode: locale,
            DisplayName: displayName,
            Author: author,
            Version: version,
            FallbackLocale: fallback,
            Format: TranslationPackFormat.CrkwTranslation,
            SourceFilePath: sourcePath,
            Strings: dict);
    }

    public static TranslationPack ParseJsonPack(string content, string? sourcePath = null, string? defaultLocale = null)
    {
        using var doc = JsonDocument.Parse(content);
        var root = doc.RootElement;

        string locale = root.TryGetProperty("locale", out var locEl) && locEl.ValueKind == JsonValueKind.String
            ? locEl.GetString()!
            : defaultLocale ?? "custom";
        string name = root.TryGetProperty("name", out var nameEl) && nameEl.ValueKind == JsonValueKind.String
            ? nameEl.GetString()!
            : locale;
        string author = root.TryGetProperty("author", out var authEl) && authEl.ValueKind == JsonValueKind.String
            ? authEl.GetString()!
            : "Community";
        string version = root.TryGetProperty("version", out var verEl) && verEl.ValueKind == JsonValueKind.String
            ? verEl.GetString()!
            : "1.0.0";
        string fallback = root.TryGetProperty("fallback", out var fbEl) && fbEl.ValueKind == JsonValueKind.String
            ? fbEl.GetString()!
            : "en-GB";

        var dict = new Dictionary<string, string>(StringComparer.Ordinal);
        var stringsRoot = root.TryGetProperty("strings", out var strEl) && strEl.ValueKind == JsonValueKind.Object
            ? strEl
            : root;

        foreach (var prop in stringsRoot.EnumerateObject())
        {
            if (prop.Value.ValueKind == JsonValueKind.String &&
                prop.Name is not ("locale" or "name" or "author" or "version" or "fallback"))
            {
                dict[prop.Name] = prop.Value.GetString() ?? "";
            }
        }

        return new TranslationPack(
            LocaleCode: locale,
            DisplayName: name,
            Author: author,
            Version: version,
            FallbackLocale: fallback,
            Format: TranslationPackFormat.Json,
            SourceFilePath: sourcePath,
            Strings: dict);
    }

    public static string SerializeToCrkwTranslation(TranslationPack pack)
    {
        ArgumentNullException.ThrowIfNull(pack);
        var sb = new StringBuilder();
        sb.AppendLine(CrkwHeader);
        sb.AppendLine(CultureInfo.InvariantCulture, $"@locale: {pack.LocaleCode}");
        sb.AppendLine(CultureInfo.InvariantCulture, $"@name: {pack.DisplayName}");
        sb.AppendLine(CultureInfo.InvariantCulture, $"@author: {pack.Author}");
        sb.AppendLine(CultureInfo.InvariantCulture, $"@version: {pack.Version}");
        sb.AppendLine(CultureInfo.InvariantCulture, $"@fallback: {pack.FallbackLocale}");
        sb.AppendLine("---");
        foreach (var kv in pack.Strings.OrderBy(k => k.Key, StringComparer.Ordinal))
        {
            var escaped = kv.Value.Replace("\r\n", "\n", StringComparison.Ordinal).Replace("\n", "\\n", StringComparison.Ordinal);
            sb.AppendLine(CultureInfo.InvariantCulture, $"{kv.Key} = {escaped}");
        }
        return sb.ToString();
    }

    public static string SerializeToJson(TranslationPack pack)
    {
        ArgumentNullException.ThrowIfNull(pack);
        var payload = new
        {
            locale = pack.LocaleCode,
            name = pack.DisplayName,
            author = pack.Author,
            version = pack.Version,
            fallback = pack.FallbackLocale,
            strings = pack.Strings.OrderBy(k => k.Key, StringComparer.Ordinal).ToDictionary(k => k.Key, v => v.Value)
        };
        return JsonSerializer.Serialize(payload, IndentedJsonOptions);
    }
}
