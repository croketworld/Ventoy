using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Ventoy2026.Core.Models;

namespace Ventoy2026.WinForms.Services;

/// <summary>
/// Invokes the Ventoy 2026 console executable (ventoy2026.exe) via command-line arguments
/// and parses its structured --json and --json-progress output streams.
/// Guarantees a single source of truth between CLI and WinForms Desktop UI.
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

        // Fall back to PATH resolution
        return "ventoy2026.exe";
    }

    public async Task<IReadOnlyList<UsbDriveInfo>> ListDrivesAsync(
        bool installedOnly = false,
        string lang = "es",
        Action<string>? onCommandPreview = null,
        CancellationToken ct = default)
    {
        var args = new List<string> { "list", "--json", "--lang", lang };
        if (installedOnly) args.Add("--installed-only");

        var (exitCode, stdout, _) = await RunCaptureAsync(args, onCommandPreview, ct);
        if (exitCode != 0 || string.IsNullOrWhiteSpace(stdout))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<List<UsbDriveInfo>>(stdout.Trim(), JsonOptions) ?? [];
        }
        catch
        {
            return [];
        }
    }

    public Task<OperationResult> InstallAsync(
        string driveLetter,
        string partitionStyle,
        string fileSystem,
        string clusterKey,
        string? reservedSpace,
        bool align4Kb,
        bool dryRun,
        string lang,
        IProgress<OperationProgress>? progress = null,
        Action<string>? onCommandPreview = null,
        CancellationToken ct = default)
    {
        var args = new List<string>
        {
            "install",
            "--drive", driveLetter,
            "--partition", partitionStyle.ToLowerInvariant(),
            "--fs", fileSystem.ToLowerInvariant(),
            "--cluster", clusterKey.ToLowerInvariant(),
            "--align4k", align4Kb ? "true" : "false",
            "--lang", lang,
            "--yes",
            "--json-progress"
        };

        if (!string.IsNullOrWhiteSpace(reservedSpace))
        {
            args.Add("--reserve");
            args.Add(reservedSpace.Trim());
        }

        if (dryRun) args.Add("--dry-run");

        return RunStreamingOperationAsync(args, progress, onCommandPreview, ct);
    }

    public Task<OperationResult> UpdateAsync(
        string? driveLetter,
        bool updateAll,
        bool dryRun,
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

        if (dryRun) args.Add("--dry-run");

        return RunStreamingOperationAsync(args, progress, onCommandPreview, ct);
    }

    public async Task<IReadOnlyList<BootImageInfo>> ListImagesAsync(
        string driveLetter,
        string lang = "es",
        Action<string>? onCommandPreview = null,
        CancellationToken ct = default)
    {
        var args = new List<string> { "images", "list", "--drive", driveLetter, "--json", "--lang", lang };
        var (exitCode, stdout, _) = await RunCaptureAsync(args, onCommandPreview, ct);
        if (exitCode != 0 || string.IsNullOrWhiteSpace(stdout))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<List<BootImageInfo>>(stdout.Trim(), JsonOptions) ?? [];
        }
        catch
        {
            return [];
        }
    }

    public Task<OperationResult> AddImageAsync(
        string driveLetter,
        string sourceFilePath,
        string? targetSubFolder,
        string? alias,
        bool dryRun,
        string lang,
        IProgress<OperationProgress>? progress = null,
        Action<string>? onCommandPreview = null,
        CancellationToken ct = default)
    {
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

        if (!string.IsNullOrWhiteSpace(alias))
        {
            args.Add("--alias");
            args.Add(alias.Trim());
        }

        if (dryRun) args.Add("--dry-run");

        return RunStreamingOperationAsync(args, progress, onCommandPreview, ct);
    }

    public async Task<OperationResult> RemoveImageAsync(
        string driveLetter,
        string relativeImagePath,
        bool dryRun,
        string lang,
        Action<string>? onCommandPreview = null,
        CancellationToken ct = default)
    {
        var args = new List<string>
        {
            "images", "remove",
            "--drive", driveLetter,
            "--image", relativeImagePath,
            "--yes",
            "--json",
            "--lang", lang
        };
        if (dryRun) args.Add("--dry-run");

        return await RunSingleResultAsync(args, onCommandPreview, ct);
    }

    public async Task<string> GetVentoyJsonAsync(
        string driveLetter,
        string lang = "es",
        Action<string>? onCommandPreview = null,
        CancellationToken ct = default)
    {
        var args = new List<string> { "menu", "show", "--drive", driveLetter, "--json", "--lang", lang };
        var (_, stdout, _) = await RunCaptureAsync(args, onCommandPreview, ct);
        return string.IsNullOrWhiteSpace(stdout) ? "{}" : stdout.Trim();
    }

    public async Task<OperationResult> SaveBootMenuOrderAsync(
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
        var args = new List<string>
        {
            "menu", "order",
            "--drive", driveLetter,
            "--timeout", Math.Max(0, timeoutSeconds).ToString(),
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

        if (dryRun) args.Add("--dry-run");

        return await RunSingleResultAsync(args, onCommandPreview, ct);
    }

    public async Task<OperationResult> SetImageAliasAsync(
        string driveLetter,
        string imagePath,
        string alias,
        bool dryRun,
        string lang,
        Action<string>? onCommandPreview = null,
        CancellationToken ct = default)
    {
        var args = new List<string>
        {
            "menu", "alias",
            "--drive", driveLetter,
            "--image", imagePath,
            "--alias", alias,
            "--json",
            "--lang", lang
        };
        if (dryRun) args.Add("--dry-run");

        return await RunSingleResultAsync(args, onCommandPreview, ct);
    }

    public async Task<IReadOnlyList<UnattendedAssignment>> ListUnattendedAsync(
        string driveLetter,
        string lang = "es",
        Action<string>? onCommandPreview = null,
        CancellationToken ct = default)
    {
        var args = new List<string> { "unattended", "list", "--drive", driveLetter, "--json", "--lang", lang };
        var (exitCode, stdout, _) = await RunCaptureAsync(args, onCommandPreview, ct);
        if (exitCode != 0 || string.IsNullOrWhiteSpace(stdout))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<List<UnattendedAssignment>>(stdout.Trim(), JsonOptions) ?? [];
        }
        catch
        {
            return [];
        }
    }

    public async Task<OperationResult> CreateUnattendedAsync(
        string driveLetter,
        UnattendedProfile profile,
        bool dryRun,
        string lang,
        Action<string>? onCommandPreview = null,
        CancellationToken ct = default)
    {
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
            "--password", profile.Password,
            "--locale", profile.Locale,
            "--keyboard", profile.KeyboardLayout,
            "--timeout", Math.Max(0, profile.TimeoutSeconds).ToString(),
            "--json",
            "--lang", lang
        };

        if (!string.IsNullOrWhiteSpace(profile.ProductKey))
        {
            args.Add("--product-key");
            args.Add(profile.ProductKey.Trim());
        }

        if (!profile.BypassWin11Requirements) args.Add("--no-bypass-win11");
        if (!profile.EnableSsh) args.Add("--no-ssh");
        if (dryRun) args.Add("--dry-run");

        return await RunSingleResultAsync(args, onCommandPreview, ct);
    }

    public async Task<OperationResult> RemoveUnattendedAsync(
        string driveLetter,
        string relativeImagePath,
        bool dryRun,
        string lang,
        Action<string>? onCommandPreview = null,
        CancellationToken ct = default)
    {
        var args = new List<string>
        {
            "unattended", "remove",
            "--drive", driveLetter,
            "--image", relativeImagePath,
            "--yes",
            "--json",
            "--lang", lang
        };
        if (dryRun) args.Add("--dry-run");

        return await RunSingleResultAsync(args, onCommandPreview, ct);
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

        var (exitCode, stdout, _) = await RunCaptureAsync(args, onCommandPreview, ct);
        if (exitCode != 0 || string.IsNullOrWhiteSpace(stdout)) return [];
        try
        {
            return JsonSerializer.Deserialize<List<OfficialIsoEntry>>(stdout.Trim(), JsonOptions) ?? [];
        }
        catch
        {
            return [];
        }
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
        if (dryRun) args.Add("--dry-run");
        return RunStreamingOperationAsync(args, progress, onCommandPreview, ct);
    }

    public Task<OperationResult> ImportTranslationAsync(
        string filePath,
        Action<string>? onCommandPreview = null,
        CancellationToken ct = default)
    {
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
        var sb = new StringBuilder();
        sb.Append(Path.GetFileName(ExecutablePath));
        foreach (var arg in args)
        {
            sb.Append(' ');
            sb.Append(arg.Contains(' ') ? $"\"{arg}\"" : arg);
        }
        return sb.ToString();
    }

    private async Task<OperationResult> RunSingleResultAsync(
        IReadOnlyList<string> args,
        Action<string>? onCommandPreview,
        CancellationToken ct)
    {
        var (exitCode, stdout, stderr) = await RunCaptureAsync(args, onCommandPreview, ct);
        var trimmed = stdout.Trim();
        if (!string.IsNullOrWhiteSpace(trimmed))
        {
            try
            {
                var parsed = JsonSerializer.Deserialize<OperationResult>(trimmed, JsonOptions);
                if (parsed is not null) return parsed;
            }
            catch
            {
                // Fall back to plain output
            }
        }

        return new OperationResult
        {
            Success = exitCode == 0,
            ExitCode = exitCode,
            Message = !string.IsNullOrWhiteSpace(stderr) ? stderr.Trim() : trimmed
        };
    }

    private async Task<OperationResult> RunStreamingOperationAsync(
        IReadOnlyList<string> args,
        IProgress<OperationProgress>? progress,
        Action<string>? onCommandPreview,
        CancellationToken ct)
    {
        onCommandPreview?.Invoke(FormatCommandPreview(args));

        var psi = CreateStartInfo(args);
        try
        {
            using var process = Process.Start(psi);
            if (process is null)
            {
                return new OperationResult
                {
                    Success = false,
                    ExitCode = -1,
                    Message = $"Unable to start '{ExecutablePath}'."
                };
            }

            OperationResult? finalResult = null;
            var stderrTask = process.StandardError.ReadToEndAsync(ct);

            while (!process.StandardOutput.EndOfStream)
            {
                var line = await process.StandardOutput.ReadLineAsync(ct);
                if (string.IsNullOrWhiteSpace(line)) continue;

                var trimmed = line.Trim();
                if (!trimmed.StartsWith('{')) continue;

                try
                {
                    using var doc = JsonDocument.Parse(trimmed);
                    if (doc.RootElement.TryGetProperty("Percentage", out _))
                    {
                        var snap = JsonSerializer.Deserialize<OperationProgress>(trimmed, JsonOptions);
                        if (snap is not null) progress?.Report(snap);
                    }
                    else if (doc.RootElement.TryGetProperty("Success", out _))
                    {
                        finalResult = JsonSerializer.Deserialize<OperationResult>(trimmed, JsonOptions);
                    }
                }
                catch
                {
                    // Ignore non-JSON diagnostic lines
                }
            }

            var stderr = await stderrTask;
            await process.WaitForExitAsync(ct);

            return finalResult ?? new OperationResult
            {
                Success = process.ExitCode == 0,
                ExitCode = process.ExitCode,
                Message = process.ExitCode == 0 ? "OK" : stderr.Trim()
            };
        }
        catch (Exception ex)
        {
            return new OperationResult
            {
                Success = false,
                ExitCode = -1,
                Message = ex.Message
            };
        }
    }

    private async Task<(int ExitCode, string StdOut, string StdErr)> RunCaptureAsync(
        IReadOnlyList<string> args,
        Action<string>? onCommandPreview,
        CancellationToken ct)
    {
        onCommandPreview?.Invoke(FormatCommandPreview(args));

        var psi = CreateStartInfo(args);
        try
        {
            using var process = Process.Start(psi);
            if (process is null) return (-1, string.Empty, $"Unable to start '{ExecutablePath}'.");

            var stdoutTask = process.StandardOutput.ReadToEndAsync(ct);
            var stderrTask = process.StandardError.ReadToEndAsync(ct);
            await process.WaitForExitAsync(ct);

            return (process.ExitCode, await stdoutTask, await stderrTask);
        }
        catch (Exception ex)
        {
            return (-1, string.Empty, ex.Message);
        }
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
}
