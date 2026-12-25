using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using Ventoy2026.Core.Models;
using Ventoy2026.Core.Services;

namespace Ventoy2026.WinForms.Services;

/// <summary>
/// Invokes the Ventoy 2026 console executable (ventoy2026.exe) via command-line arguments
/// and parses its structured --json and --json-progress output streams.
/// Enforces strict standards: atomic 1-line try blocks, specific exceptions, and invariant formatting.
/// </summary>
public sealed class VentoyCliClient
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public string ExecutablePath { get; }

    public VentoyCliClient(string? customExecutablePath = null)
    {
        ExecutablePath = customExecutablePath ?? LocateCliExecutable();
    }

    public static string LocateCliExecutable()
    {
        var baseDir = AppContext.BaseDirectory;
        var candidates = new[]
        {
            Path.Combine(baseDir, "ventoy2026.exe"),
            Path.Combine(baseDir, "ventoy2026"),
            Path.GetFullPath(Path.Combine(baseDir, "..", "..", "..", "..", "Ventoy2026.Cli", "bin", "Debug", "net11.0", "ventoy2026.exe")),
            Path.GetFullPath(Path.Combine(baseDir, "..", "..", "..", "..", "Ventoy2026.Cli", "bin", "Release", "net11.0", "ventoy2026.exe"))
        };

        foreach (var candidate in candidates)
        {
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        return "ventoy2026.exe";
    }

    public async Task<IReadOnlyList<UsbDriveInfo>> ListDrivesAsync(
        bool installedOnly = false,
        string lang = "es-ES",
        Action<string>? onCommandPreview = null,
        CancellationToken ct = default)
    {
        var args = new List<string> { "list", "--json", "--lang", lang };
        if (installedOnly)
        {
            args.Add("--installed-only");
        }

        return await ReadListAsync<UsbDriveInfo>(args, onCommandPreview, ct);
    }

    public Task<OperationResult> InstallAsync(
        UsbDriveInfo drive,
        string partitionStyle,
        string fileSystem,
        string clusterKey,
        string? reservedSpace,
        bool align4Kb,
        bool dryRun,
        bool acceptsProtectionRisk,
        string lang,
        IProgress<OperationProgress>? progress = null,
        Action<string>? onCommandPreview = null,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(drive);
        ArgumentNullException.ThrowIfNull(partitionStyle);
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(clusterKey);

        var args = new List<string>
        {
            "install",
            "--drive", drive.DriveLetterOrMount,
            "--partition", partitionStyle.ToUpperInvariant(),
            "--fs", fileSystem.ToUpperInvariant(),
            "--cluster", clusterKey.ToUpperInvariant(),
            "--align4k", align4Kb ? "true" : "false",
            "--lang", lang,
            "--yes",
            "--json-progress"
        };

        args.AddRange(ChosenDrive.GetArguments(drive));

        if (!string.IsNullOrWhiteSpace(reservedSpace))
        {
            args.Add("--reserve");
            args.Add(reservedSpace.Trim());
        }

        if (dryRun)
        {
            args.Add("--dry-run");
        }

        if (acceptsProtectionRisk)
        {
            args.Add("--accept-protection-risk");
        }

        return RunStreamingOperationAsync(args, progress, onCommandPreview, ct);
    }

    public Task<OperationResult> UpdateAsync(
        string? driveLetter,
        bool updateAll,
        bool dryRun,
        bool acceptsProtectionRisk,
        string lang,
        IProgress<OperationProgress>? progress = null,
        Action<string>? onCommandPreview = null,
        CancellationToken ct = default)
    {
        var args = new List<string> { "update", "--lang", lang, "--yes", "--json-progress" };
        if (updateAll)
        {
            args.Add("--all");
        }
        else if (!string.IsNullOrWhiteSpace(driveLetter))
        {
            args.Add("--drive");
            args.Add(driveLetter);
        }

        if (dryRun)
        {
            args.Add("--dry-run");
        }

        if (acceptsProtectionRisk)
        {
            args.Add("--accept-protection-risk");
        }

        return RunStreamingOperationAsync(args, progress, onCommandPreview, ct);
    }

    public async Task<IReadOnlyList<BootImageInfo>> ListImagesAsync(
        string driveLetter,
        string lang = "es-ES",
        Action<string>? onCommandPreview = null,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(driveLetter);
        var args = new List<string> { "images", "list", "--drive", driveLetter, "--json", "--lang", lang };
        return await ReadListAsync<BootImageInfo>(args, onCommandPreview, ct);
    }

    public Task<OperationResult> AddImageAsync(
        string driveLetter,
        string sourceFilePath,
        string? targetSubFolder,
        string? menuAlias,
        bool dryRun,
        string lang,
        IProgress<OperationProgress>? progress = null,
        Action<string>? onCommandPreview = null,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(driveLetter);
        ArgumentNullException.ThrowIfNull(sourceFilePath);

        var args = new List<string>
        {
            "images", "add",
            "--drive", driveLetter,
            "--file", sourceFilePath,
            "--lang", lang,
            "--json-progress"
        };

        if (!string.IsNullOrWhiteSpace(targetSubFolder))
        {
            args.Add("--folder");
            args.Add(targetSubFolder.Trim());
        }

        if (!string.IsNullOrWhiteSpace(menuAlias))
        {
            args.Add("--alias");
            args.Add(menuAlias.Trim());
        }

        if (dryRun)
        {
            args.Add("--dry-run");
        }

        return RunStreamingOperationAsync(args, progress, onCommandPreview, ct);
    }

    public Task<OperationResult> RemoveImageAsync(
        string driveLetter,
        string relativeImagePath,
        bool dryRun,
        string lang,
        Action<string>? onCommandPreview = null,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(driveLetter);
        ArgumentNullException.ThrowIfNull(relativeImagePath);

        var args = new List<string>
        {
            "images", "remove",
            "--drive", driveLetter,
            "--image", relativeImagePath,
            "--yes",
            "--json",
            "--lang", lang
        };

        if (dryRun)
        {
            args.Add("--dry-run");
        }

        return RunSingleResultAsync(args, onCommandPreview, ct);
    }

    public async Task<string> GetVentoyJsonAsync(
        string driveLetter,
        string lang = "es-ES",
        Action<string>? onCommandPreview = null,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(driveLetter);
        var args = new List<string> { "menu", "show", "--drive", driveLetter, "--json", "--lang", lang };
        var (_, stdout, _) = await RunCaptureAsync(args, onCommandPreview, ct);
        return string.IsNullOrWhiteSpace(stdout) ? "{}" : stdout.Trim();
    }

    public Task<OperationResult> SaveBootMenuOrderAsync(
        string driveLetter,
        IReadOnlyList<string> orderedImages,
        string? defaultImage,
        int timeoutSeconds,
        string menuMode,
        bool dryRun,
        string lang,
        Action<string>? onCommandPreview = null,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(driveLetter);
        ArgumentNullException.ThrowIfNull(orderedImages);
        ArgumentNullException.ThrowIfNull(menuMode);

        var args = new List<string>
        {
            "menu", "order",
            "--drive", driveLetter,
            "--timeout", Math.Max(0, timeoutSeconds).ToString(CultureInfo.InvariantCulture),
            "--mode", menuMode,
            "--json",
            "--lang", lang
        };

        if (orderedImages.Count > 0)
        {
            args.Add("--images");
            args.Add(string.Join(",", orderedImages));
        }

        if (!string.IsNullOrWhiteSpace(defaultImage))
        {
            args.Add("--default");
            args.Add(defaultImage);
        }

        if (dryRun)
        {
            args.Add("--dry-run");
        }

        return RunSingleResultAsync(args, onCommandPreview, ct);
    }

    public Task<OperationResult> SetImageAliasAsync(
        string driveLetter,
        string imagePath,
        string alias,
        bool dryRun,
        string lang,
        Action<string>? onCommandPreview = null,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(driveLetter);
        ArgumentNullException.ThrowIfNull(imagePath);

        var args = new List<string>
        {
            "menu", "alias",
            "--drive", driveLetter,
            "--image", imagePath,
            "--alias", alias ?? string.Empty,
            "--json",
            "--lang", lang
        };

        if (dryRun)
        {
            args.Add("--dry-run");
        }

        return RunSingleResultAsync(args, onCommandPreview, ct);
    }

    public async Task<IReadOnlyList<UnattendedAssignment>> ListUnattendedAsync(
        string driveLetter,
        string lang = "es-ES",
        Action<string>? onCommandPreview = null,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(driveLetter);
        var args = new List<string> { "unattended", "list", "--drive", driveLetter, "--json", "--lang", lang };
        return await ReadListAsync<UnattendedAssignment>(args, onCommandPreview, ct);
    }

    public Task<OperationResult> CreateUnattendedAsync(
        string driveLetter,
        UnattendedProfile profile,
        bool dryRun,
        string lang,
        Action<string>? onCommandPreview = null,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(driveLetter);
        ArgumentNullException.ThrowIfNull(profile);

        var osToken = profile.OsFamily switch
        {
            UnattendedOsFamily.Windows11 => "win11",
            UnattendedOsFamily.Windows10 => "win10",
            UnattendedOsFamily.UbuntuAutoinstall => "ubuntu",
            UnattendedOsFamily.DebianPreseed => "debian",
            UnattendedOsFamily.FedoraKickstart => "fedora",
            _ => "win11"
        };

        var args = new List<string>
        {
            "unattended", "create",
            "--drive", driveLetter,
            "--image", profile.TargetImagePath,
            "--os", osToken,
            "--hostname", profile.ComputerName,
            "--user", profile.Username,
            "--locale", profile.Locale,
            "--keyboard", profile.KeyboardLayout,
            "--timeout", Math.Max(0, profile.TimeoutSeconds).ToString(CultureInfo.InvariantCulture),
            "--json",
            "--lang", lang
        };

        if (!string.IsNullOrWhiteSpace(profile.Password))
        {
            args.Add("--password");
            args.Add(profile.Password);
        }
        if (!string.IsNullOrWhiteSpace(profile.ProductKey))
        {
            args.Add("--product-key");
            args.Add(profile.ProductKey.Trim());
        }

        if (!profile.BypassWin11Requirements) args.Add("--no-bypass-win11");
        if (!profile.EnableSsh) args.Add("--no-ssh");
        if (dryRun) args.Add("--dry-run");

        return RunSingleResultAsync(args, onCommandPreview, ct);
    }

    public Task<OperationResult> RemoveUnattendedAsync(
        string driveLetter,
        string relativeImagePath,
        bool dryRun,
        string lang,
        Action<string>? onCommandPreview = null,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(driveLetter);
        ArgumentNullException.ThrowIfNull(relativeImagePath);

        var args = new List<string>
        {
            "unattended", "remove",
            "--drive", driveLetter,
            "--image", relativeImagePath,
            "--yes",
            "--json",
            "--lang", lang
        };

        if (dryRun)
        {
            args.Add("--dry-run");
        }

        return RunSingleResultAsync(args, onCommandPreview, ct);
    }

    public async Task<IReadOnlyList<OfficialIsoEntry>> ListCatalogAsync(
        string? category = null,
        string lang = "es-ES",
        Action<string>? onCommandPreview = null,
        CancellationToken ct = default)
    {
        var args = new List<string> { "catalog", "list", "--json", "--lang", lang };
        if (!string.IsNullOrWhiteSpace(category))
        {
            args.Add("--category");
            args.Add(category);
        }

        return await ReadListAsync<OfficialIsoEntry>(args, onCommandPreview, ct);
    }

    public Task<OperationResult> DownloadCatalogAsync(
        string driveLetter,
        IReadOnlyList<string> orderedIds,
        string position,
        string folder,
        bool dryRun,
        string lang,
        IProgress<OperationProgress>? progress = null,
        Action<string>? onCommandPreview = null,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(driveLetter);
        ArgumentNullException.ThrowIfNull(orderedIds);

        var args = new List<string>
        {
            "catalog", "download",
            "--drive", driveLetter,
            "--ids", string.Join(",", orderedIds),
            "--position", position,
            "--folder", folder,
            "--lang", lang,
            "--json-progress"
        };

        if (dryRun)
        {
            args.Add("--dry-run");
        }

        return RunStreamingOperationAsync(args, progress, onCommandPreview, ct);
    }

    public Task<OperationResult> ImportTranslationAsync(
        string filePath,
        Action<string>? onCommandPreview = null,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(filePath);
        var args = new List<string> { "lang", "import", "--file", filePath, "--json" };
        return RunSingleResultAsync(args, onCommandPreview, ct);
    }

    public Task<OperationResult> InstallItRepairIsoAsync(
        string driveLetter,
        bool includeSupportIso,
        bool dryRun,
        string lang,
        IProgress<OperationProgress>? progress = null,
        Action<string>? onCommandPreview = null,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(driveLetter);

        var args = new List<string>
        {
            "repair", "install",
            "--drive", driveLetter,
            "--lang", lang,
            "--json-progress"
        };

        if (includeSupportIso) args.Add("--include-support");
        if (dryRun) args.Add("--dry-run");

        return RunStreamingOperationAsync(args, progress, onCommandPreview, ct);
    }

    public string FormatCommandPreview(IEnumerable<string> args)
    {
        ArgumentNullException.ThrowIfNull(args);
        var sb = new StringBuilder();
        sb.Append(Path.GetFileName(ExecutablePath));

        foreach (var arg in args)
        {
            sb.Append(' ');
            sb.Append(arg.Contains(' ', StringComparison.Ordinal) ? $"\"{arg}\"" : arg);
        }

        return sb.ToString();
    }

    private async Task<OperationResult> RunSingleResultAsync(
        IReadOnlyList<string> args,
        Action<string>? onCommandPreview,
        CancellationToken ct)
    {
        var (exitCode, stdout, stderr) = await RunCaptureAsync(args, onCommandPreview, ct);
        var parsed = TryDeserializeResult(stdout);
        if (parsed is not null)
        {
            return parsed;
        }

        var message = !string.IsNullOrWhiteSpace(stderr) ? stderr.Trim() : stdout.Trim();
        return new OperationResult(exitCode == 0, message, exitCode: exitCode);
    }

    private async Task<OperationResult> RunStreamingOperationAsync(
        IReadOnlyList<string> args,
        IProgress<OperationProgress>? progress,
        Action<string>? onCommandPreview,
        CancellationToken ct)
    {
        onCommandPreview?.Invoke(FormatCommandPreview(args));

        using var process = TryStartProcess(CreateStartInfo(args), out var startError);
        if (process is null)
        {
            return OperationResult.Fail(startError ?? $"Unable to start '{ExecutablePath}'.", -1);
        }

        return await ConsumeProcessStreamAsync(process, progress, ct);
    }

    private static async Task<OperationResult> ConsumeProcessStreamAsync(
        Process process,
        IProgress<OperationProgress>? progress,
        CancellationToken ct)
    {
        OperationResult? finalResult = null;
        var stderrTask = process.StandardError.ReadToEndAsync(ct);

        while (await process.StandardOutput.ReadLineAsync(ct) is { } line)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            var trimmed = line.Trim();
            if (!trimmed.StartsWith('{', StringComparison.Ordinal))
            {
                continue;
            }

            if (TryParseStreamLine(trimmed, out var snap, out var res))
            {
                if (snap is not null) progress?.Report(snap);

                // With several drives there are several results: one failure is enough to say it.
                if (res is not null && finalResult is not { Success: false }) finalResult = res;
            }
        }

        var stderr = await stderrTask;
        await process.WaitForExitAsync(ct);

        return finalResult ?? new OperationResult(
            process.ExitCode == 0,
            process.ExitCode == 0 ? "OK" : stderr.Trim(),
            exitCode: process.ExitCode);
    }

    /// <summary>Reads a list. A failure is not the same as an empty list.</summary>
    private async Task<IReadOnlyList<T>> ReadListAsync<T>(List<string> args, Action<string>? onCommandPreview, CancellationToken ct)
    {
        var (exitCode, stdout, stderr) = await RunCaptureAsync(args, onCommandPreview, ct);
        return exitCode == 0
            ? TryDeserializeList<T>(stdout)
            : throw new VentoyConfigurationException(TryDeserializeResult(stdout)?.Message ?? stderr.Trim());
    }

    private async Task<(int ExitCode, string StdOut, string StdErr)> RunCaptureAsync(
        IReadOnlyList<string> args,
        Action<string>? onCommandPreview,
        CancellationToken ct)
    {
        onCommandPreview?.Invoke(FormatCommandPreview(args));

        using var process = TryStartProcess(CreateStartInfo(args), out var startError);
        if (process is null)
        {
            return (-1, string.Empty, startError ?? $"Unable to start '{ExecutablePath}'.");
        }

        var stdoutTask = process.StandardOutput.ReadToEndAsync(ct);
        var stderrTask = process.StandardError.ReadToEndAsync(ct);
        await process.WaitForExitAsync(ct);

        return (process.ExitCode, await stdoutTask, await stderrTask);
    }

    private ProcessStartInfo CreateStartInfo(IReadOnlyList<string> args)
    {
        var psi = new ProcessStartInfo
        {
            FileName = ExecutablePath,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        foreach (var arg in args)
        {
            psi.ArgumentList.Add(arg);
        }

        return psi;
    }

    // ── Atomic 1-line try helpers ────────────────────────────────────────────

    private static Process? TryStartProcess(ProcessStartInfo psi, out string? error)
    {
        error = null;
        try { return Process.Start(psi); }
        catch (Win32Exception ex) { error = ex.Message; return null; }
        catch (InvalidOperationException ex) { error = ex.Message; return null; }
        catch (IOException ex) { error = ex.Message; return null; }
    }

    private static List<T> TryDeserializeList<T>(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        try { return JsonSerializer.Deserialize<List<T>>(json.Trim(), JsonOptions) ?? []; }
        catch (JsonException) { return []; }
    }

    private static OperationResult? TryDeserializeResult(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try { return JsonSerializer.Deserialize<OperationResult>(json.Trim(), JsonOptions); }
        catch (JsonException) { return null; }
    }

    private static bool TryParseStreamLine(string json, out OperationProgress? progress, out OperationResult? result)
    {
        progress = null;
        result = null;

        using var doc = TryParseJsonDocument(json);
        if (doc is null)
        {
            return false;
        }

        if (doc.RootElement.TryGetProperty("Percentage", out _))
        {
            progress = TryDeserializeProgress(json);
            return progress is not null;
        }

        if (doc.RootElement.TryGetProperty("Success", out _))
        {
            result = TryDeserializeResult(json);
            return result is not null;
        }

        return false;
    }

    private static JsonDocument? TryParseJsonDocument(string json)
    {
        try { return JsonDocument.Parse(json); }
        catch (JsonException) { return null; }
    }

    private static OperationProgress? TryDeserializeProgress(string json)
    {
        try { return JsonSerializer.Deserialize<OperationProgress>(json, JsonOptions); }
        catch (JsonException) { return null; }
    }
}
