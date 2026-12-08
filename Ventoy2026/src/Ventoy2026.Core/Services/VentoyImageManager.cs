using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Ventoy2026.Core.Localization;
using Ventoy2026.Core.Models;

namespace Ventoy2026.Core.Services;

/// <summary>
/// Cross-platform .NET 11 implementation for managing bootable images on Partition 1
/// and reading/writing Ventoy's official /ventoy/ventoy.json boot order & menu configuration.
/// Preserves existing sections (theme, menu_class, persistence, auto_install) when saving.
/// </summary>
public sealed class VentoyImageManager(LocalizationService localization) : IVentoyImageManager
{
    private const int CopyBufferSize = 4 * 1024 * 1024; // 4 MiB streaming buffer

    private static readonly JsonSerializerOptions PrettyJsonOptions = new()
    {
        WriteIndented = true
    };

    private static readonly HashSet<string> SkippedDirectories = new(StringComparer.OrdinalIgnoreCase)
    {
        "ventoy",
        "System Volume Information",
        "$RECYCLE.BIN",
        ".Trashes",
        ".Spotlight-V100",
        ".fseventsd"
    };

    public async Task<IReadOnlyList<BootImageInfo>> ListImagesAsync(
        UsbDriveInfo drive,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(drive);
        var mountRoot = ResolveMountRoot(drive);
        if (mountRoot is null || !Directory.Exists(mountRoot))
        {
            return [];
        }

        var config = await LoadBootMenuConfigAsync(drive, cancellationToken);
        var discovered = new List<(string RelativePath, FileInfo Info)>();

        await Task.Run(() => ScanDirectory(mountRoot, mountRoot, discovered, cancellationToken), cancellationToken);

        var orderLookup = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < config.ImageOrder.Count; i++)
        {
            var norm = VentoyImageFormats.NormalizeVentoyPath(config.ImageOrder[i]);
            orderLookup.TryAdd(norm, i);
        }

        var sorted = discovered
            .OrderBy(x => orderLookup.TryGetValue(x.RelativePath, out var idx) ? idx : int.MaxValue)
            .ThenBy(x => x.RelativePath, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var results = new List<BootImageInfo>(sorted.Count);
        for (int i = 0; i < sorted.Count; i++)
        {
            var (relPath, info) = sorted[i];
            config.Aliases.TryGetValue(relPath, out var alias);
            var isDefault = !string.IsNullOrWhiteSpace(config.DefaultImage) &&
                            string.Equals(
                                VentoyImageFormats.NormalizeVentoyPath(config.DefaultImage),
                                relPath,
                                StringComparison.OrdinalIgnoreCase);

            results.Add(new BootImageInfo
            {
                RelativePath = relPath,
                FileName = info.Name,
                SizeBytes = info.Length,
                Extension = NormalizeExtensionLower(info.Extension),
                Alias = alias,
                OrderIndex = i + 1,
                IsDefault = isDefault
            });
        }

        return results;
    }

    public async Task<OperationResult> AddImageAsync(
        UsbDriveInfo drive,
        string sourceFilePath,
        string? targetSubFolder = null,
        string? menuAlias = null,
        bool dryRun = false,
        IProgress<OperationProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(drive);
        ArgumentNullException.ThrowIfNull(sourceFilePath);
        var cleanSource = sourceFilePath.Trim().Trim('"');
        if (!VentoyImageFormats.IsSupported(cleanSource))
        {
            return new OperationResult
            {
                Success = false,
                ExitCode = 1,
                Message = localization.T("images.error.unsupported_ext", string.Join(", ", VentoyImageFormats.SupportedExtensions))
            };
        }

        var fileName = Path.GetFileName(cleanSource);
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return new OperationResult
            {
                Success = false,
                ExitCode = 1,
                Message = localization.T("images.error.file_not_found", cleanSource)
            };
        }

        var sanitizedSubFolder = SanitizeSubFolder(targetSubFolder);
        var relativePath = string.IsNullOrEmpty(sanitizedSubFolder)
            ? VentoyImageFormats.NormalizeVentoyPath(fileName)
            : VentoyImageFormats.NormalizeVentoyPath($"{sanitizedSubFolder}/{fileName}");

        if (dryRun)
        {
            return await SimulateCopyAsync(drive, fileName, relativePath, menuAlias, progress, cancellationToken);
        }

        if (!File.Exists(cleanSource))
        {
            return new OperationResult
            {
                Success = false,
                ExitCode = 2,
                Message = localization.T("images.error.file_not_found", cleanSource)
            };
        }

        var mountRoot = ResolveMountRoot(drive);
        if (mountRoot is null || !Directory.Exists(mountRoot))
        {
            return new OperationResult
            {
                Success = false,
                ExitCode = 3,
                Message = localization.T("images.error.not_mounted", drive.DriveLetterOrMount)
            };
        }

        var sourceInfo = new FileInfo(cleanSource);
        DriveInfo? driveInfo = null;
        try { driveInfo = new DriveInfo(mountRoot); }
        catch (ArgumentException) { driveInfo = null; }
        catch (IOException) { driveInfo = null; }

        if (driveInfo is not null)
        {
            long? freeSpace = null;
            try { freeSpace = driveInfo.IsReady ? driveInfo.AvailableFreeSpace : null; }
            catch (IOException) { freeSpace = null; }

            if (freeSpace.HasValue && freeSpace.Value < sourceInfo.Length)
            {
                return new OperationResult
                {
                    Success = false,
                    ExitCode = 4,
                    Message = localization.T(
                        "images.error.no_space",
                        UsbDriveInfo.FormatSize(sourceInfo.Length),
                        UsbDriveInfo.FormatSize(freeSpace.Value))
                };
            }
        }

        var targetDir = string.IsNullOrEmpty(sanitizedSubFolder)
            ? mountRoot
            : Path.Combine(mountRoot, sanitizedSubFolder.Replace('/', Path.DirectorySeparatorChar));

        var destinationPath = Path.GetFullPath(Path.Combine(targetDir, fileName));
        var normalizedMountRoot = Path.GetFullPath(mountRoot);
        if (!destinationPath.StartsWith(normalizedMountRoot, StringComparison.OrdinalIgnoreCase))
        {
            return new OperationResult
            {
                Success = false,
                ExitCode = 5,
                Message = localization.T("images.error.invalid_path", relativePath)
            };
        }

        Directory.CreateDirectory(targetDir);

        progress?.Report(new OperationProgress
        {
            Percentage = 0,
            Stage = localization.T("images.progress.copying", fileName, "0.0 MB/s")
        });

        try
        {
            await CopyImageStreamAsync(cleanSource, destinationPath, fileName, sourceInfo.Length, progress, cancellationToken);
        }
        catch (IOException ex)
        {
            return ReportCopyError(ex.Message, progress);
        }
        catch (UnauthorizedAccessException ex)
        {
            return ReportCopyError(ex.Message, progress);
        }

        progress?.Report(new OperationProgress
        {
            Percentage = 98,
            Stage = localization.T("images.progress.updating_json")
        });

        var config = await LoadBootMenuConfigAsync(drive, cancellationToken);
        if (!config.ImageOrder.Any(p => string.Equals(VentoyImageFormats.NormalizeVentoyPath(p), relativePath, StringComparison.OrdinalIgnoreCase)))
        {
            config.ImageOrder.Add(relativePath);
        }

        if (!string.IsNullOrWhiteSpace(menuAlias))
        {
            config.Aliases[relativePath] = menuAlias.Trim();
        }

        await SaveBootMenuConfigAsync(drive, config, dryRun: false, cancellationToken);

        progress?.Report(new OperationProgress
        {
            Percentage = 100,
            Stage = localization.T("progress.completed"),
            IsCompleted = true
        });

        return new OperationResult
        {
            Success = true,
            ExitCode = 0,
            Message = localization.T("images.add.success", relativePath, drive.DriveLetterOrMount)
        };
    }

    private async Task CopyImageStreamAsync(
        string cleanSource,
        string destinationPath,
        string fileName,
        long sourceLength,
        IProgress<OperationProgress>? progress,
        CancellationToken cancellationToken)
    {
        var buffer = new byte[CopyBufferSize];
        long totalBytes = Math.Max(1, sourceLength);
        long copiedBytes = 0;
        var sw = Stopwatch.StartNew();
        int lastReportedPct = -1;

        await using var srcStream = new FileStream(cleanSource, FileMode.Open, FileAccess.Read, FileShare.Read, CopyBufferSize, useAsync: true);
        await using var dstStream = new FileStream(destinationPath, FileMode.Create, FileAccess.Write, FileShare.None, CopyBufferSize, useAsync: true);

        int read;
        while ((read = await srcStream.ReadAsync(buffer, cancellationToken)) > 0)
        {
            await dstStream.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
            copiedBytes += read;

            var pct = (int)Math.Min(96, Math.Round((double)copiedBytes / totalBytes * 96.0));
            if (pct > lastReportedPct)
            {
                lastReportedPct = pct;
                var mbPerSec = sw.Elapsed.TotalSeconds > 0.05
                    ? (copiedBytes / (1024.0 * 1024.0)) / sw.Elapsed.TotalSeconds
                    : 0.0;
                progress?.Report(new OperationProgress
                {
                    Percentage = pct,
                    Stage = localization.T("images.progress.copying", fileName, $"{mbPerSec:0.0} MB/s")
                });
            }
        }

        await dstStream.FlushAsync(cancellationToken);
    }

    private static OperationResult ReportCopyError(string message, IProgress<OperationProgress>? progress)
    {
        progress?.Report(new OperationProgress
        {
            Percentage = 100,
            Stage = message,
            IsError = true
        });

        return new OperationResult
        {
            Success = false,
            ExitCode = 1,
            Message = message
        };
    }

    public async Task<OperationResult> RemoveImageAsync(
        UsbDriveInfo drive,
        string relativeImagePath,
        bool dryRun = false,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(drive);
        var normPath = VentoyImageFormats.NormalizeVentoyPath(relativeImagePath);
        if (dryRun)
        {
            return new OperationResult
            {
                Success = true,
                ExitCode = 0,
                Message = $"[DRY-RUN] {localization.T("images.remove.success", normPath)}"
            };
        }

        var mountRoot = ResolveMountRoot(drive);
        if (mountRoot is null || !Directory.Exists(mountRoot))
        {
            return new OperationResult
            {
                Success = false,
                ExitCode = 3,
                Message = localization.T("images.error.not_mounted", drive.DriveLetterOrMount)
            };
        }

        var relOsPath = normPath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
        var fullPath = Path.GetFullPath(Path.Combine(mountRoot, relOsPath));
        var normalizedMountRoot = Path.GetFullPath(mountRoot);

        if (!fullPath.StartsWith(normalizedMountRoot, StringComparison.OrdinalIgnoreCase))
        {
            return new OperationResult
            {
                Success = false,
                ExitCode = 5,
                Message = localization.T("images.error.invalid_path", normPath)
            };
        }

        if (!File.Exists(fullPath))
        {
            return new OperationResult
            {
                Success = false,
                ExitCode = 2,
                Message = localization.T("images.error.file_not_found", normPath)
            };
        }

        File.Delete(fullPath);

        var config = await LoadBootMenuConfigAsync(drive, cancellationToken);
        for (int i = config.ImageOrder.Count - 1; i >= 0; i--)
        {
            if (string.Equals(VentoyImageFormats.NormalizeVentoyPath(config.ImageOrder[i]), normPath, StringComparison.OrdinalIgnoreCase))
            {
                config.ImageOrder.RemoveAt(i);
            }
        }
        config.Aliases.Remove(normPath);
        if (!string.IsNullOrWhiteSpace(config.DefaultImage) &&
            string.Equals(VentoyImageFormats.NormalizeVentoyPath(config.DefaultImage), normPath, StringComparison.OrdinalIgnoreCase))
        {
            config.DefaultImage = null;
        }

        await SaveBootMenuConfigAsync(drive, config, dryRun: false, cancellationToken);

        return new OperationResult
        {
            Success = true,
            ExitCode = 0,
            Message = localization.T("images.remove.success", normPath)
        };
    }

    public async Task<VentoyBootMenuConfig> LoadBootMenuConfigAsync(
        UsbDriveInfo drive,
        CancellationToken cancellationToken = default)
    {
        var config = new VentoyBootMenuConfig();
        var jsonPath = GetVentoyJsonPath(drive);
        if (jsonPath is null || !File.Exists(jsonPath))
        {
            return config;
        }

        string raw;
        try { raw = await File.ReadAllTextAsync(jsonPath, cancellationToken); }
        catch (IOException) { return config; }
        catch (UnauthorizedAccessException) { return config; }

        JsonNode? parsed;
        try { parsed = JsonNode.Parse(raw); }
        catch (JsonException) { return config; }

        var root = parsed?.AsObject();
        if (root is null) return config;

        if (root["image_list"] is JsonArray imageList)
        {
            foreach (var item in imageList)
            {
                var val = item?.GetValue<string>();
                if (!string.IsNullOrWhiteSpace(val))
                {
                    config.ImageOrder.Add(VentoyImageFormats.NormalizeVentoyPath(val));
                }
            }
        }

        if (root["menu_alias"] is JsonArray aliasList)
        {
            foreach (var entry in aliasList)
            {
                if (entry is JsonObject obj)
                {
                    var img = obj["image"]?.GetValue<string>();
                    var alias = obj["alias"]?.GetValue<string>();
                    if (!string.IsNullOrWhiteSpace(img) && !string.IsNullOrWhiteSpace(alias))
                    {
                        config.Aliases[VentoyImageFormats.NormalizeVentoyPath(img)] = alias.Trim();
                    }
                }
            }
        }

        if (root["control"] is JsonArray controlList)
        {
            foreach (var entry in controlList)
            {
                if (entry is not JsonObject obj) continue;
                foreach (var kvp in obj)
                {
                    var strVal = kvp.Value?.ToString();
                    if (kvp.Key.Equals("VTOY_DEFAULT_IMAGE", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(strVal))
                    {
                        config.DefaultImage = VentoyImageFormats.NormalizeVentoyPath(strVal);
                    }
                    else if (kvp.Key.Equals("VTOY_MENU_TIMEOUT", StringComparison.OrdinalIgnoreCase) &&
                             int.TryParse(strVal, NumberStyles.Integer, CultureInfo.InvariantCulture, out var timeoutSec))
                    {
                        config.MenuTimeoutSeconds = Math.Max(0, timeoutSec);
                    }
                    else if (kvp.Key.Equals("VTOY_DEFAULT_MENU_MODE", StringComparison.OrdinalIgnoreCase) &&
                             int.TryParse(strVal, NumberStyles.Integer, CultureInfo.InvariantCulture, out var modeInt))
                    {
                        config.DefaultMenuMode = modeInt == 1 ? VentoyMenuMode.TreeView : VentoyMenuMode.ListView;
                    }
                }
            }
        }

        return config;
    }

    public async Task<OperationResult> SaveBootMenuConfigAsync(
        UsbDriveInfo drive,
        VentoyBootMenuConfig config,
        bool dryRun = false,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(drive);
        ArgumentNullException.ThrowIfNull(config);
        if (dryRun)
        {
            return new OperationResult
            {
                Success = true,
                ExitCode = 0,
                Message = $"[DRY-RUN] {localization.T("menu_order.saved", drive.DriveLetterOrMount)}"
            };
        }

        var jsonPath = GetVentoyJsonPath(drive);
        if (jsonPath is null)
        {
            return new OperationResult
            {
                Success = false,
                ExitCode = 3,
                Message = localization.T("images.error.not_mounted", drive.DriveLetterOrMount)
            };
        }

        JsonObject root = new();
        if (File.Exists(jsonPath))
        {
            string? existing = null;
            try { existing = await File.ReadAllTextAsync(jsonPath, cancellationToken); }
            catch (IOException) { existing = null; }

            if (existing is not null)
            {
                JsonNode? parsed = null;
                try { parsed = JsonNode.Parse(existing); }
                catch (JsonException) { parsed = null; }
                root = parsed?.AsObject() ?? new JsonObject();
            }
        }

        ApplyConfigToJsonObject(root, config);

        var ventoyDir = Path.GetDirectoryName(jsonPath)!;
        Directory.CreateDirectory(ventoyDir);
        await File.WriteAllTextAsync(jsonPath, root.ToJsonString(PrettyJsonOptions), cancellationToken);

        return new OperationResult
        {
            Success = true,
            ExitCode = 0,
            Message = localization.T("menu_order.saved", drive.DriveLetterOrMount)
        };
    }

    public string BuildVentoyJsonPreview(VentoyBootMenuConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        var root = new JsonObject();
        ApplyConfigToJsonObject(root, config);
        return root.ToJsonString(PrettyJsonOptions);
    }

    private static void ApplyConfigToJsonObject(JsonObject root, VentoyBootMenuConfig config)
    {
        // 1. Update control array while preserving user-defined keys
        var preservedControls = new List<JsonObject>();
        var managedKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "VTOY_DEFAULT_MENU_MODE",
            "VTOY_DEFAULT_IMAGE",
            "VTOY_MENU_TIMEOUT"
        };

        if (root["control"] is JsonArray existingControl)
        {
            foreach (var item in existingControl)
            {
                if (item is JsonObject obj && obj.Count > 0)
                {
                    var key = obj.First().Key;
                    if (!managedKeys.Contains(key))
                    {
                        preservedControls.Add((JsonObject)obj.DeepClone());
                    }
                }
            }
        }

        var newControl = new JsonArray
        {
            new JsonObject { ["VTOY_DEFAULT_MENU_MODE"] = ((int)config.DefaultMenuMode).ToString(CultureInfo.InvariantCulture) }
        };

        if (!string.IsNullOrWhiteSpace(config.DefaultImage))
        {
            newControl.Add(new JsonObject
            {
                ["VTOY_DEFAULT_IMAGE"] = VentoyImageFormats.NormalizeVentoyPath(config.DefaultImage)
            });
        }

        if (config.MenuTimeoutSeconds > 0)
        {
            newControl.Add(new JsonObject
            {
                ["VTOY_MENU_TIMEOUT"] = config.MenuTimeoutSeconds.ToString(CultureInfo.InvariantCulture)
            });
        }

        foreach (var preserved in preservedControls)
        {
            newControl.Add(preserved);
        }

        root["control"] = newControl;

        // 2. Write explicit boot load order in Ventoy's official image_list array
        if (config.ImageOrder.Count > 0)
        {
            var imageArray = new JsonArray();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var path in config.ImageOrder)
            {
                var norm = VentoyImageFormats.NormalizeVentoyPath(path);
                if (seen.Add(norm))
                {
                    imageArray.Add(norm);
                }
            }
            root["image_list"] = imageArray;
        }
        else
        {
            root.Remove("image_list");
        }

        // 3. Write friendly menu_alias entries
        var nonEmptyAliases = config.Aliases
            .Where(kv => !string.IsNullOrWhiteSpace(kv.Value))
            .ToList();

        if (nonEmptyAliases.Count > 0)
        {
            var aliasArray = new JsonArray();
            foreach (var (imagePath, aliasText) in nonEmptyAliases)
            {
                aliasArray.Add(new JsonObject
                {
                    ["image"] = VentoyImageFormats.NormalizeVentoyPath(imagePath),
                    ["alias"] = aliasText.Trim()
                });
            }
            root["menu_alias"] = aliasArray;
        }
        else
        {
            root.Remove("menu_alias");
        }
    }

    private async Task<OperationResult> SimulateCopyAsync(
        UsbDriveInfo drive,
        string fileName,
        string relativePath,
        string? alias,
        IProgress<OperationProgress>? progress,
        CancellationToken ct)
    {
        int[] checkpoints = [10, 28, 47, 65, 84, 96, 100];
        foreach (var pct in checkpoints)
        {
            progress?.Report(new OperationProgress
            {
                Percentage = pct,
                Stage = pct < 100
                    ? localization.T("images.progress.copying", fileName, "148.5 MB/s")
                    : localization.T("progress.completed"),
                IsCompleted = pct == 100
            });
            await Task.Delay(180, ct);
        }

        var aliasSuffix = string.IsNullOrWhiteSpace(alias) ? string.Empty : $" (alias: {alias})";
        return new OperationResult
        {
            Success = true,
            ExitCode = 0,
            Message = $"[DRY-RUN] {localization.T("images.add.success", relativePath + aliasSuffix, drive.DriveLetterOrMount)}"
        };
    }

    private static void ScanDirectory(
        string rootDir,
        string currentDir,
        List<(string RelativePath, FileInfo Info)> results,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        IEnumerable<string> files;
        try { files = Directory.EnumerateFiles(currentDir); }
        catch (IOException) { return; }
        catch (UnauthorizedAccessException) { return; }

        foreach (var file in files)
        {
            if (!VentoyImageFormats.IsSupported(file)) continue;
            var rel = Path.GetRelativePath(rootDir, file);
            results.Add((VentoyImageFormats.NormalizeVentoyPath(rel), new FileInfo(file)));
        }

        IEnumerable<string> subDirs;
        try { subDirs = Directory.EnumerateDirectories(currentDir); }
        catch (IOException) { return; }
        catch (UnauthorizedAccessException) { return; }

        foreach (var dir in subDirs)
        {
            var dirName = Path.GetFileName(dir);
            if (string.IsNullOrWhiteSpace(dirName) || dirName.StartsWith('.', StringComparison.Ordinal) || SkippedDirectories.Contains(dirName))
            {
                continue;
            }
            ScanDirectory(rootDir, dir, results, ct);
        }
    }

    private static string? ResolveMountRoot(UsbDriveInfo drive)
    {
        if (!string.IsNullOrWhiteSpace(drive.DataPartitionMountPoint))
        {
            return drive.DataPartitionMountPoint;
        }

        if (drive.DriveLetterOrMount.Length == 2 && drive.DriveLetterOrMount[1] == ':')
        {
            return $"{drive.DriveLetterOrMount}\\";
        }

        return null;
    }

    private static string? GetVentoyJsonPath(UsbDriveInfo drive)
    {
        var root = ResolveMountRoot(drive);
        return root is null ? null : Path.Combine(root, "ventoy", "ventoy.json");
    }

    [SuppressMessage("Globalization", "CA1308:Normalize strings to uppercase", Justification = "BootImageInfo.Extension is documented lowercase (e.g. .iso) for UI and Ventoy conventions.")]
    private static string NormalizeExtensionLower(string ext) => ext.ToLowerInvariant();

    private static string SanitizeSubFolder(string? subFolder)
    {
        if (string.IsNullOrWhiteSpace(subFolder)) return string.Empty;
        var clean = subFolder.Trim().Replace('\\', '/').Trim('/');
        if (clean.Contains("..", StringComparison.Ordinal)) return string.Empty;
        return clean;
    }
}
