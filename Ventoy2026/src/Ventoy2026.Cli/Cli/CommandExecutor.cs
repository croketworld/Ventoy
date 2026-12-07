using System.Text.Json;
using Ventoy2026.Cli.Ui;
using Ventoy2026.Core.Models;
using Ventoy2026.Core.Services;

namespace Ventoy2026.Cli.Cli;

/// <summary>
/// Executes non-interactive CLI commands (list, install, update, images, menu, help, version).
/// Supports --json / --json-progress so Phase 3 WinForms can invoke and parse live progress.
/// </summary>
public sealed class CommandExecutor(VentoyOrchestrator orchestrator, ConsoleRenderer ui)
{
    public async Task<int> ExecuteAsync(ParsedCommand cmd, CancellationToken ct = default)
    {
        var loc = orchestrator.Localization;

        switch (cmd.Kind)
        {
            case CliCommandKind.Error:
                ui.WriteError(cmd.ErrorMessage ?? loc.T("menu.invalid"));
                return 1;

            case CliCommandKind.Version:
                Console.WriteLine($"{loc.T("app.title")} — v2.0.0 ({loc.T("app.url")})");
                return 0;

            case CliCommandKind.Help:
                Console.WriteLine($"{loc.T("app.title")} ({loc.T("app.url")})");
                Console.WriteLine();
                Console.WriteLine(loc.T("help.body"));
                return 0;

            case CliCommandKind.List:
                return await ExecuteListAsync(cmd, ct);

            case CliCommandKind.Install:
                return await ExecuteInstallAsync(cmd, ct);

            case CliCommandKind.Update:
                return await ExecuteUpdateAsync(cmd, ct);

            case CliCommandKind.ImagesList:
                return await ExecuteImagesListAsync(cmd, ct);

            case CliCommandKind.ImagesAdd:
                return await ExecuteImagesAddAsync(cmd, ct);

            case CliCommandKind.ImagesRemove:
                return await ExecuteImagesRemoveAsync(cmd, ct);

            case CliCommandKind.MenuShow:
                return await ExecuteMenuShowAsync(cmd, ct);

            case CliCommandKind.MenuOrder:
                return await ExecuteMenuOrderAsync(cmd, ct);

            case CliCommandKind.MenuAlias:
                return await ExecuteMenuAliasAsync(cmd, ct);

            default:
                return 0;
        }
    }

    private async Task<int> ExecuteListAsync(ParsedCommand cmd, CancellationToken ct)
    {
        var loc = orchestrator.Localization;
        var drives = cmd.InstalledOnly
            ? await orchestrator.GetInstalledDrivesAsync(ct)
            : await orchestrator.GetAllDrivesAsync(ct);

        if (cmd.JsonOutput)
        {
            Console.WriteLine(JsonSerializer.Serialize(drives));
            return 0;
        }

        if (drives.Count == 0)
        {
            ui.WriteWarning(cmd.InstalledOnly ? loc.T("drive.none_installed") : loc.T("drive.none_found"));
            return 0;
        }

        var installedTag = loc.T("drive.installed_tag");
        for (int i = 0; i < drives.Count; i++)
        {
            Console.WriteLine($"  {i + 1}. {drives[i].GetDisplayLabel(installedTag)}");
        }
        return 0;
    }

    private async Task<int> ExecuteInstallAsync(ParsedCommand cmd, CancellationToken ct)
    {
        var loc = orchestrator.Localization;
        if (string.IsNullOrWhiteSpace(cmd.DriveTarget))
        {
            ui.WriteError(loc.T("cli.error.missing_drive"));
            return 1;
        }

        var drives = await orchestrator.GetAllDrivesAsync(ct);
        var drive = FindDrive(drives, cmd.DriveTarget);
        if (drive is null)
        {
            ui.WriteError(loc.T("cli.error.drive_not_found", cmd.DriveTarget));
            return 2;
        }

        var options = new InstallOptions
        {
            TargetDrive = drive,
            PartitionStyle = cmd.PartitionStyle,
            FileSystem = cmd.FileSystem,
            ClusterSize = cmd.ClusterSize,
            ReservedSpaceMb = cmd.ReservedSpaceMb,
            AlignPartition4Kb = cmd.Align4Kb,
            SecureBootSupport = cmd.SecureBoot,
            VolumeLabel = cmd.VolumeLabel,
            DryRun = cmd.DryRun
        };

        if (!cmd.AutoConfirm)
        {
            var c1 = ui.ReadYesNoOrBack(loc.T("install.confirm1", drive.DriveLetterOrMount), defaultYes: false, allowBack: false);
            if (c1 != true)
            {
                ui.WriteWarning(loc.T("install.cancelled"));
                return 0;
            }
            var c2 = ui.ReadYesNoOrBack(loc.T("install.confirm2", drive.DriveLetterOrMount), defaultYes: false, allowBack: false);
            if (c2 != true)
            {
                ui.WriteWarning(loc.T("install.cancelled"));
                return 0;
            }
        }

        if (!cmd.JsonOutput)
        {
            ui.WriteInfo(loc.T("install.running", drive.DriveLetterOrMount));
            Console.WriteLine();
        }

        var progress = CreateProgressHandler(cmd.JsonOutput);
        var result = await orchestrator.InstallAsync(options, progress, ct);

        if (cmd.JsonOutput)
        {
            Console.WriteLine(JsonSerializer.Serialize(result));
        }
        else if (result.Success)
        {
            Console.WriteLine();
            ui.WriteSuccess(result.Message);
        }
        else
        {
            Console.WriteLine();
            ui.WriteError(loc.T("install.failed", drive.DriveLetterOrMount, result.Message));
        }

        return result.Success ? 0 : (result.ExitCode == 0 ? 1 : result.ExitCode);
    }

    private async Task<int> ExecuteUpdateAsync(ParsedCommand cmd, CancellationToken ct)
    {
        var loc = orchestrator.Localization;
        var installed = await orchestrator.GetInstalledDrivesAsync(ct);

        if (cmd.UpdateAll)
        {
            if (installed.Count == 0)
            {
                ui.WriteWarning(loc.T("drive.none_installed"));
                return 0;
            }

            var allOk = true;
            for (int i = 0; i < installed.Count; i++)
            {
                var d = installed[i];
                if (!cmd.JsonOutput)
                {
                    ui.WriteInfo(loc.T("update.running_all", installed.Count, i + 1, installed.Count, d.DriveLetterOrMount));
                }

                var res = await orchestrator.UpdateAsync(d, cmd.DryRun, CreateProgressHandler(cmd.JsonOutput), ct);
                if (cmd.JsonOutput)
                {
                    Console.WriteLine(JsonSerializer.Serialize(res));
                }
                else if (!res.Success)
                {
                    allOk = false;
                    ui.WriteError(loc.T("update.failed", d.DriveLetterOrMount, res.Message));
                }
            }

            if (!cmd.JsonOutput && allOk)
            {
                Console.WriteLine();
                ui.WriteSuccess(loc.T("update.all_success", installed.Count));
            }
            return allOk ? 0 : 1;
        }

        if (string.IsNullOrWhiteSpace(cmd.DriveTarget))
        {
            ui.WriteError(loc.T("cli.error.missing_drive"));
            return 1;
        }

        var target = FindDrive(installed, cmd.DriveTarget);
        if (target is null)
        {
            ui.WriteError(loc.T("cli.error.drive_not_found", cmd.DriveTarget));
            return 2;
        }

        if (!cmd.JsonOutput)
        {
            ui.WriteInfo(loc.T("update.running", target.DriveLetterOrMount));
            Console.WriteLine();
        }

        var result = await orchestrator.UpdateAsync(target, cmd.DryRun, CreateProgressHandler(cmd.JsonOutput), ct);
        if (cmd.JsonOutput)
        {
            Console.WriteLine(JsonSerializer.Serialize(result));
        }
        else if (result.Success)
        {
            Console.WriteLine();
            ui.WriteSuccess(result.Message);
        }
        else
        {
            Console.WriteLine();
            ui.WriteError(loc.T("update.failed", target.DriveLetterOrMount, result.Message));
        }

        return result.Success ? 0 : (result.ExitCode == 0 ? 1 : result.ExitCode);
    }

    private async Task<int> ExecuteImagesListAsync(ParsedCommand cmd, CancellationToken ct)
    {
        var loc = orchestrator.Localization;
        var (drive, exitCode) = await ResolveInstalledDriveAsync(cmd, ct);
        if (drive is null) return exitCode;

        var images = await orchestrator.ListImagesAsync(drive, ct);
        if (cmd.JsonOutput)
        {
            Console.WriteLine(JsonSerializer.Serialize(images));
            return 0;
        }

        if (images.Count == 0)
        {
            ui.WriteWarning(loc.T("images.list.empty"));
            return 0;
        }

        var defTag = loc.T("images.list.default_tag");
        foreach (var img in images)
        {
            var marker = img.IsDefault ? $" [{defTag}]" : string.Empty;
            var aliasPart = string.IsNullOrWhiteSpace(img.Alias) ? string.Empty : $" — \"{img.Alias}\"";
            Console.WriteLine($"  {img.OrderIndex}. {img.RelativePath} ({img.FormattedSize}){aliasPart}{marker}");
        }
        return 0;
    }

    private async Task<int> ExecuteImagesAddAsync(ParsedCommand cmd, CancellationToken ct)
    {
        var loc = orchestrator.Localization;
        var (drive, exitCode) = await ResolveInstalledDriveAsync(cmd, ct);
        if (drive is null) return exitCode;

        if (string.IsNullOrWhiteSpace(cmd.SourceFilePath))
        {
            ui.WriteError(loc.T("cli.error.missing_file"));
            return 1;
        }

        if (!cmd.JsonOutput)
        {
            ui.WriteInfo(loc.T("images.add.running", drive.DriveLetterOrMount));
            Console.WriteLine();
        }

        var result = await orchestrator.AddImageAsync(
            drive,
            cmd.SourceFilePath,
            cmd.TargetSubFolder,
            cmd.MenuAlias,
            cmd.DryRun,
            CreateProgressHandler(cmd.JsonOutput),
            ct);

        if (cmd.JsonOutput)
        {
            Console.WriteLine(JsonSerializer.Serialize(result));
        }
        else if (result.Success)
        {
            Console.WriteLine();
            ui.WriteSuccess(result.Message);
        }
        else
        {
            Console.WriteLine();
            ui.WriteError(result.Message);
        }

        return result.Success ? 0 : (result.ExitCode == 0 ? 1 : result.ExitCode);
    }

    private async Task<int> ExecuteImagesRemoveAsync(ParsedCommand cmd, CancellationToken ct)
    {
        var loc = orchestrator.Localization;
        var (drive, exitCode) = await ResolveInstalledDriveAsync(cmd, ct);
        if (drive is null) return exitCode;

        if (string.IsNullOrWhiteSpace(cmd.ImagePath))
        {
            ui.WriteError(loc.T("cli.error.missing_image"));
            return 1;
        }

        if (!cmd.AutoConfirm)
        {
            var confirm = ui.ReadYesNoOrBack(loc.T("images.remove.confirm", cmd.ImagePath), defaultYes: false, allowBack: false);
            if (confirm != true)
            {
                ui.WriteWarning(loc.T("images.remove.cancelled"));
                return 0;
            }
        }

        var result = await orchestrator.RemoveImageAsync(drive, cmd.ImagePath, cmd.DryRun, ct);
        if (cmd.JsonOutput)
        {
            Console.WriteLine(JsonSerializer.Serialize(result));
        }
        else if (result.Success)
        {
            ui.WriteSuccess(result.Message);
        }
        else
        {
            ui.WriteError(result.Message);
        }

        return result.Success ? 0 : (result.ExitCode == 0 ? 1 : result.ExitCode);
    }

    private async Task<int> ExecuteMenuShowAsync(ParsedCommand cmd, CancellationToken ct)
    {
        var (drive, exitCode) = await ResolveInstalledDriveAsync(cmd, ct);
        if (drive is null) return exitCode;

        var config = await orchestrator.LoadBootMenuConfigAsync(drive, ct);
        if (cmd.JsonOutput)
        {
            Console.WriteLine(orchestrator.BuildVentoyJsonPreview(config));
            return 0;
        }

        Console.WriteLine(orchestrator.BuildVentoyJsonPreview(config));
        return 0;
    }

    private async Task<int> ExecuteMenuOrderAsync(ParsedCommand cmd, CancellationToken ct)
    {
        var loc = orchestrator.Localization;
        var (drive, exitCode) = await ResolveInstalledDriveAsync(cmd, ct);
        if (drive is null) return exitCode;

        if (cmd.OrderedImages.Count == 0 && cmd.DefaultImage is null && !cmd.MenuTimeoutSeconds.HasValue && !cmd.MenuMode.HasValue)
        {
            ui.WriteError(loc.T("cli.error.missing_images_order"));
            return 1;
        }

        var config = await orchestrator.LoadBootMenuConfigAsync(drive, ct);
        if (cmd.OrderedImages.Count > 0)
        {
            config.ImageOrder = [.. cmd.OrderedImages];
        }
        if (!string.IsNullOrWhiteSpace(cmd.DefaultImage))
        {
            config.DefaultImage = VentoyImageFormats.NormalizeVentoyPath(cmd.DefaultImage);
        }
        if (cmd.MenuTimeoutSeconds.HasValue)
        {
            config.MenuTimeoutSeconds = cmd.MenuTimeoutSeconds.Value;
        }
        if (cmd.MenuMode.HasValue)
        {
            config.DefaultMenuMode = cmd.MenuMode.Value;
        }

        var result = await orchestrator.SaveBootMenuConfigAsync(drive, config, cmd.DryRun, ct);
        if (cmd.JsonOutput)
        {
            Console.WriteLine(JsonSerializer.Serialize(result));
        }
        else if (result.Success)
        {
            ui.WriteSuccess(result.Message);
        }
        else
        {
            ui.WriteError(result.Message);
        }

        return result.Success ? 0 : (result.ExitCode == 0 ? 1 : result.ExitCode);
    }

    private async Task<int> ExecuteMenuAliasAsync(ParsedCommand cmd, CancellationToken ct)
    {
        var loc = orchestrator.Localization;
        var (drive, exitCode) = await ResolveInstalledDriveAsync(cmd, ct);
        if (drive is null) return exitCode;

        if (string.IsNullOrWhiteSpace(cmd.ImagePath))
        {
            ui.WriteError(loc.T("cli.error.missing_image"));
            return 1;
        }

        var normImage = VentoyImageFormats.NormalizeVentoyPath(cmd.ImagePath);
        var config = await orchestrator.LoadBootMenuConfigAsync(drive, ct);
        if (string.IsNullOrWhiteSpace(cmd.MenuAlias))
        {
            config.Aliases.Remove(normImage);
        }
        else
        {
            config.Aliases[normImage] = cmd.MenuAlias.Trim();
        }

        var result = await orchestrator.SaveBootMenuConfigAsync(drive, config, cmd.DryRun, ct);
        if (cmd.JsonOutput)
        {
            Console.WriteLine(JsonSerializer.Serialize(result));
        }
        else if (result.Success)
        {
            ui.WriteSuccess(result.Message);
        }
        else
        {
            ui.WriteError(result.Message);
        }

        return result.Success ? 0 : (result.ExitCode == 0 ? 1 : result.ExitCode);
    }

    private async Task<(UsbDriveInfo? Drive, int ExitCode)> ResolveInstalledDriveAsync(ParsedCommand cmd, CancellationToken ct)
    {
        var loc = orchestrator.Localization;
        if (string.IsNullOrWhiteSpace(cmd.DriveTarget))
        {
            ui.WriteError(loc.T("cli.error.missing_drive"));
            return (null, 1);
        }

        var installed = await orchestrator.GetInstalledDrivesAsync(ct);
        var drive = FindDrive(installed, cmd.DriveTarget);
        if (drive is null)
        {
            ui.WriteError(loc.T("cli.error.drive_not_found", cmd.DriveTarget));
            return (null, 2);
        }

        return (drive, 0);
    }

    private IProgress<OperationProgress> CreateProgressHandler(bool jsonMode) =>
        new Progress<OperationProgress>(p =>
        {
            if (jsonMode)
            {
                Console.WriteLine(JsonSerializer.Serialize(p));
            }
            else
            {
                ui.RenderProgressBar(p);
            }
        });

    private static UsbDriveInfo? FindDrive(IReadOnlyList<UsbDriveInfo> drives, string query)
    {
        var norm = query.Trim().TrimEnd('\\', '/');
        return drives.FirstOrDefault(d =>
            d.DevicePath.Equals(norm, StringComparison.OrdinalIgnoreCase) ||
            d.DriveLetterOrMount.TrimEnd(':').Equals(norm.TrimEnd(':'), StringComparison.OrdinalIgnoreCase));
    }
}
