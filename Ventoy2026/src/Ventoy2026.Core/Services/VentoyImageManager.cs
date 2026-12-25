using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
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
        var mountRoot = VentoyDriveFiles.GetMountRoot(drive);
        if (mountRoot is null || !Directory.Exists(mountRoot))
        {
            throw new VentoyConfigurationException(localization.T("images.error.not_mounted", drive.DriveLetterOrMount));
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

        if (!File.Exists(cleanSource))
        {
            return new OperationResult
            {
                Success = false,
                ExitCode = 2,
                Message = localization.T("images.error.file_not_found", cleanSource)
            };
        }

        var mountRoot = VentoyDriveFiles.GetMountRoot(drive);
        if (mountRoot is null || !Directory.Exists(mountRoot))
        {
            return new OperationResult
            {
                Success = false,
                ExitCode = 3,
                Message = localization.T("images.error.not_mounted", drive.DriveLetterOrMount)
            };
        }

        if (dryRun)
        {
            progress?.Report(new OperationProgress(100, localization.T("progress.completed"), isCompleted: true));
            return OperationResult.Ok($"[DRY-RUN] {localization.T("images.add.success", relativePath, drive.DriveLetterOrMount)}");
        }

        // The configuration is read before the copy: if it is broken, it is better to know it now.
        var config = await LoadBootMenuConfigAsync(drive, cancellationToken);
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

        var destinationPath = VentoyDriveFiles.Resolve(mountRoot, relativePath);
        if (destinationPath is null)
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
            await CopyImageAsync(cleanSource, destinationPath, fileName, sourceInfo.Length, progress, cancellationToken);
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

        // Without a list, Ventoy shows every image. A list with only this one would hide the rest.
        if (config.ImageOrder.Count > 0 && !config.ImageOrder.Any(p => string.Equals(VentoyImageFormats.NormalizeVentoyPath(p), relativePath, StringComparison.OrdinalIgnoreCase)))
        {
            config.ImageOrder.Add(relativePath);
        }

        if (!string.IsNullOrWhiteSpace(menuAlias))
        {
            config.Aliases[relativePath] = menuAlias.Trim();
        }

        var saved = await SaveBootMenuConfigAsync(drive, config, dryRun: false, cancellationToken);
        if (!saved.Success)
        {
            return saved;
        }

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

    /// <summary>Copies under another name and renames at the end, so that half an image never looks bootable.</summary>
    private async Task CopyImageAsync(
        string cleanSource,
        string destinationPath,
        string fileName,
        long sourceLength,
        IProgress<OperationProgress>? progress,
        CancellationToken cancellationToken)
    {
        var partialPath = destinationPath + ".part";
        try
        {
            await CopyImageStreamAsync(cleanSource, partialPath, fileName, sourceLength, progress, cancellationToken);
            File.Move(partialPath, destinationPath, overwrite: true);
        }
        finally
        {
            File.Delete(partialPath);
        }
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
        if (!VentoyImageFormats.IsSupported(normPath))
        {
            return OperationResult.Fail(localization.T("images.error.unsupported_ext", string.Join(", ", VentoyImageFormats.SupportedExtensions)));
        }

        if (dryRun)
        {
            return new OperationResult
            {
                Success = true,
                ExitCode = 0,
                Message = $"[DRY-RUN] {localization.T("images.remove.success", normPath)}"
            };
        }

        var mountRoot = VentoyDriveFiles.GetMountRoot(drive);
        if (mountRoot is null || !Directory.Exists(mountRoot))
        {
            return new OperationResult
            {
                Success = false,
                ExitCode = 3,
                Message = localization.T("images.error.not_mounted", drive.DriveLetterOrMount)
            };
        }

        var fullPath = VentoyDriveFiles.Resolve(mountRoot, normPath);
        if (fullPath is null)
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

        var config = await LoadBootMenuConfigAsync(drive, cancellationToken);
        File.Delete(fullPath);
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

        var saved = await SaveBootMenuConfigAsync(drive, config, dryRun: false, cancellationToken);
        return saved.Success ? OperationResult.Ok(localization.T("images.remove.success", normPath)) : saved;
    }

    public async Task<VentoyBootMenuConfig> LoadBootMenuConfigAsync(
        UsbDriveInfo drive,
        CancellationToken cancellationToken = default)
    {
        var config = new VentoyBootMenuConfig();
        if (VentoyDriveFiles.GetJsonPath(drive) is not { } jsonPath)
        {
            return config;
        }

        var root = await VentoyDriveFiles.ReadAsync(jsonPath, localization, cancellationToken);
        config.ImageOrder = ReadPaths(root["image_list"]);
        foreach (var entry in root["menu_alias"] as JsonArray ?? [])
        {
            if (entry is JsonObject obj && VentoyDriveFiles.GetText(obj["image"]) is { } image && VentoyDriveFiles.GetText(obj["alias"]) is { } alias)
            {
                config.Aliases[VentoyImageFormats.NormalizeVentoyPath(image)] = alias.Trim();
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

        if (VentoyDriveFiles.GetMountRoot(drive) is not { } mountRoot || !Directory.Exists(mountRoot))
        {
            return OperationResult.Fail(localization.T("images.error.not_mounted", drive.DriveLetterOrMount), 3);
        }

        var jsonPath = VentoyDriveFiles.GetJsonPath(drive)!;
        var root = await VentoyDriveFiles.ReadAsync(jsonPath, localization, cancellationToken);
        var onDrive = new List<(string RelativePath, FileInfo Info)>();
        await Task.Run(() => ScanDirectory(mountRoot, mountRoot, onDrive, cancellationToken), cancellationToken);
        var order = CompleteOrder(root, config.ImageOrder, [.. onDrive.Select(item => item.RelativePath).Order(StringComparer.OrdinalIgnoreCase)]);
        ApplyConfigToJsonObject(root, config, order);
        await VentoyDriveFiles.WriteAsync(jsonPath, root, cancellationToken);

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
        ApplyConfigToJsonObject(root, config, [.. config.ImageOrder]);
        return VentoyDriveFiles.Serialize(root);
    }

    /// <summary>
    /// Ventoy only shows what is in image_list. The images that were visible and are not in the new order go at the end,
    /// instead of disappearing from the boot menu.
    /// </summary>
    private static List<string> CompleteOrder(JsonObject root, IList<string> order, List<string> onDrive)
    {
        if (order.Count == 0)
        {
            return [];
        }

        var realNames = onDrive.DistinctBy(path => path, StringComparer.OrdinalIgnoreCase).ToDictionary(path => path, StringComparer.OrdinalIgnoreCase);
        var hidden = ReadPaths(root["image_blacklist"]);
        var visible = root["image_list"] is JsonArray listed ? ReadPaths(listed) : onDrive.Except(hidden, StringComparer.OrdinalIgnoreCase);
        return [.. order
            .Select(VentoyImageFormats.NormalizeVentoyPath)
            .Concat(visible.Where(realNames.ContainsKey))
            .Select(path => realNames.GetValueOrDefault(path, path))
            .Distinct(StringComparer.OrdinalIgnoreCase)];
    }

    private static List<string> ReadPaths(JsonNode? node) =>
        [.. (node as JsonArray ?? []).Select(VentoyDriveFiles.GetText).OfType<string>().Select(VentoyImageFormats.NormalizeVentoyPath)];

    /// <summary>The boot menu does not understand escaped characters, so an alias cannot have them.</summary>
    private static string CleanAlias(string alias) =>
        string.Concat(alias.Trim().Select(letter => letter switch
        {
            '"' => '\'',
            '\\' => '/',
            _ => char.IsControl(letter) ? ' ' : letter
        }));

    private static void ApplyConfigToJsonObject(JsonObject root, VentoyBootMenuConfig config, List<string> order)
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
                if (item is not JsonObject obj)
                {
                    continue;
                }

                var others = (JsonObject)obj.DeepClone();
                foreach (var key in obj.Select(pair => pair.Key).Where(managedKeys.Contains))
                {
                    others.Remove(key);
                }

                if (others.Count > 0)
                {
                    preservedControls.Add(others);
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
        if (order.Count > 0)
        {
            root["image_list"] = new JsonArray([.. order.Select(path => JsonValue.Create(path))]);

            // Ventoy only keeps one of the two lists.
            root.Remove("image_blacklist");
        }
        else
        {
            root.Remove("image_list");
        }

        // 3. Write friendly menu_alias entries
        // The aliases of folders are not managed here, but they are kept.
        var aliases = new JsonArray([.. (root["menu_alias"] as JsonArray ?? [])
            .Where(entry => entry is JsonObject other && !other.ContainsKey("image"))
            .Select(entry => entry!.DeepClone())]);
        foreach (var (image, alias) in config.Aliases.Where(pair => !string.IsNullOrWhiteSpace(pair.Value)))
        {
            aliases.Add(new JsonObject
            {
                ["image"] = VentoyImageFormats.NormalizeVentoyPath(image),
                ["alias"] = CleanAlias(alias)
            });
        }

        root.Remove("menu_alias");
        if (aliases.Count > 0)
        {
            root["menu_alias"] = aliases;
        }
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
