using System.Text.Json;
using Ventoy2026.Cli.Ui;
using Ventoy2026.Core.Models;
using Ventoy2026.Core.Services;
using Ventoy2026.Core.Services.Installation;

namespace Ventoy2026.Cli.Cli;

/// <summary>
/// Executes non-interactive CLI commands (list, install, update, images, menu, help, version).
/// Supports --json / --json-progress so Phase 3 WinForms can invoke and parse live progress.
/// </summary>
public sealed class CommandExecutor(VentoyOrchestrator orchestrator, ConsoleRenderer ui)
{
    private const int DrivesNotRead = 3;

    /// <summary>Gets the version of the program.</summary>
    public static string ProgramVersion => typeof(CommandExecutor).Assembly.GetName().Version!.ToString();

    /// <summary>Runs a command.</summary>
    /// <param name="cmd">Command.</param>
    /// <param name="ct">Cancellation. It has no effect while a drive is being written.</param>
    /// <returns>The exit code.</returns>
    public async Task<int> ExecuteAsync(ParsedCommand cmd, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(cmd);
        try
        {
            return await ExecuteCommandAsync(cmd, ct);
        }
        catch (DriveDetectionException exception)
        {
            return Fail(cmd, orchestrator.Localization.T("drive.detection_failed", exception.Message), DrivesNotRead);
        }
        catch (Exception exception) when (exception is VentoyConfigurationException or IOException or UnauthorizedAccessException)
        {
            return Fail(cmd, exception.Message, 1);
        }
    }

    private static int Fail(ParsedCommand cmd, string message, int exitCode)
    {
        if (cmd.JsonOutput)
        {
            Console.WriteLine(JsonSerializer.Serialize(OperationResult.Fail(message, exitCode)));
        }
        else
        {
            ConsoleRenderer.WriteError(message);
        }

        return exitCode;
    }

    private async Task<int> ExecuteCommandAsync(ParsedCommand cmd, CancellationToken ct)
    {
        var loc = orchestrator.Localization;

        switch (cmd.Kind)
        {
            case CliCommandKind.Error:
                ConsoleRenderer.WriteError(cmd.ErrorMessage ?? loc.T("menu.invalid"));
                return 1;

            case CliCommandKind.Version:
                Console.WriteLine($"{loc.T("app.title")} — v{ProgramVersion} ({loc.T("app.url")})");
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

            case CliCommandKind.UnattendedList:
                return await ExecuteUnattendedListAsync(cmd, ct);

            case CliCommandKind.UnattendedCreate:
                return await ExecuteUnattendedCreateAsync(cmd, ct);

            case CliCommandKind.UnattendedRemove:
                return await ExecuteUnattendedRemoveAsync(cmd, ct);

            case CliCommandKind.CatalogList:
                return ExecuteCatalogList(cmd);

            case CliCommandKind.CatalogDownload:
                return await ExecuteCatalogDownloadAsync(cmd, ct);

            case CliCommandKind.LangList:
                return ExecuteLangList(cmd);

            case CliCommandKind.LangImport:
                return ExecuteLangImport(cmd);

            case CliCommandKind.LangExport:
                return ExecuteLangExport(cmd);

            case CliCommandKind.RepairInstall:
                return await ExecuteRepairInstallAsync(cmd, ct);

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
            ConsoleRenderer.WriteWarning(cmd.InstalledOnly ? loc.T("drive.none_installed") : loc.T("drive.none_found"));
            return 0;
        }

        var installedTag = loc.T("drive.installed_tag");
        for (int i = 0; i < drives.Count; i++)
        {
            Console.WriteLine($"  {i + 1}. {drives[i].GetDisplayLabel(installedTag)}");

            // On Linux the options go to a shell. In Windows, the window already gives them.
            if (drives[i].PhysicalDriveNumber is null && ChosenDrive.GetShellArguments(drives[i]) is { } identity)
            {
                Console.WriteLine($"     {identity}");
            }
        }
        return 0;
    }

    /// <summary>Gives the text that says why the drive cannot be taken for the chosen one, or null if it is.</summary>
    private static string? FindIdentityProblem(ParsedCommand cmd, UsbDriveInfo drive)
    {
        var chosen = new ChosenDrive(cmd.HardwareId, cmd.HardwareModel, cmd.HardwareSize);
        if (chosen == new ChosenDrive(HardwareId: null) || chosen.Matches(drive))
        {
            return null;
        }

        if (!ChosenDrive.CanIdentify(drive))
        {
            return "drive.unidentified";
        }

        if (chosen.IsComplete || new ChosenDrive(drive.HardwareId).IsComplete)
        {
            return "drive.changed";
        }

        return HardwareIdentity.HasSerial(drive.HardwareId) ? "drive.no_unique_id" : "drive.no_serial";
    }

    /// <summary>Asks only if there is somebody to answer. "--yes" does not accept this risk.</summary>
    private bool AcceptsRisk(ParsedCommand cmd, string reason) =>
        cmd.AcceptsProtectionRisk || (!cmd.AutoConfirm && !cmd.JsonOutput && ui.AskAboutProtection(reason));

    private void WriteRiskHint(ParsedCommand cmd, OperationResult result)
    {
        if (cmd.AutoConfirm && result.ExitCode == ProtectionQuestion.ExitCode)
        {
            ConsoleRenderer.WriteWarning(orchestrator.Localization.T("protection.flag_hint"));
        }
    }

    private async Task<int> ExecuteInstallAsync(ParsedCommand cmd, CancellationToken ct)
    {
        var loc = orchestrator.Localization;
        if (string.IsNullOrWhiteSpace(cmd.DriveTarget))
        {
            return Fail(cmd, loc.T("cli.error.missing_drive"), 1);
        }

        var drives = await orchestrator.GetAllDrivesAsync(ct);
        var drive = FindDrive(drives, cmd.DriveTarget);
        if (drive is null)
        {
            return Fail(cmd, loc.T("cli.error.drive_not_found", cmd.DriveTarget), 2);
        }

        if (FindIdentityProblem(cmd, drive) is { } problem)
        {
            return Fail(cmd, loc.T(problem, cmd.DriveTarget), 2);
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
                ConsoleRenderer.WriteWarning(loc.T("install.cancelled"));
                return 0;
            }
            var c2 = ui.ReadYesNoOrBack(loc.T("install.confirm2", drive.DriveLetterOrMount), defaultYes: false, allowBack: false);
            if (c2 != true)
            {
                ConsoleRenderer.WriteWarning(loc.T("install.cancelled"));
                return 0;
            }
        }

        if (!cmd.JsonOutput)
        {
            ConsoleRenderer.WriteInfo(loc.T("install.running", drive.DriveLetterOrMount));
            Console.WriteLine();
        }

        var progress = CreateProgressHandler(cmd.JsonOutput);
        var result = await orchestrator.RunProtectedAsync(() => orchestrator.InstallAsync(options, progress, ct), reason => AcceptsRisk(cmd, reason));

        if (cmd.JsonOutput)
        {
            Console.WriteLine(JsonSerializer.Serialize(result));
        }
        else if (result.Success)
        {
            Console.WriteLine();
            ConsoleRenderer.WriteSuccess(result.Message);
        }
        else
        {
            Console.WriteLine();
            ConsoleRenderer.WriteError(loc.T("install.failed", drive.DriveLetterOrMount, result.Message));
            WriteRiskHint(cmd, result);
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
                ConsoleRenderer.WriteWarning(loc.T("drive.none_installed"));
                return 0;
            }

            var allOk = true;
            for (int i = 0; i < installed.Count; i++)
            {
                var d = installed[i];
                if (!cmd.JsonOutput)
                {
                    ConsoleRenderer.WriteInfo(loc.T("update.running_all", installed.Count, i + 1, installed.Count, d.DriveLetterOrMount));
                }

                var res = await orchestrator.RunProtectedAsync(
                    () => orchestrator.UpdateAsync(d, cmd.DryRun, CreateProgressHandler(cmd.JsonOutput), ct),
                    reason => AcceptsRisk(cmd, reason));
                allOk &= res.Success;
                if (cmd.JsonOutput)
                {
                    Console.WriteLine(JsonSerializer.Serialize(res));
                }
                else if (!res.Success)
                {
                    ConsoleRenderer.WriteError(loc.T("update.failed", d.DriveLetterOrMount, res.Message));
                    WriteRiskHint(cmd, res);
                }
            }

            if (!cmd.JsonOutput && allOk)
            {
                Console.WriteLine();
                ConsoleRenderer.WriteSuccess(loc.T("update.all_success", installed.Count));
            }
            return allOk ? 0 : 1;
        }

        if (string.IsNullOrWhiteSpace(cmd.DriveTarget))
        {
            return Fail(cmd, loc.T("cli.error.missing_drive"), 1);
        }

        var target = FindDrive(installed, cmd.DriveTarget);
        if (target is null)
        {
            return Fail(cmd, loc.T("cli.error.drive_not_found", cmd.DriveTarget), 2);
        }

        if (!cmd.JsonOutput)
        {
            ConsoleRenderer.WriteInfo(loc.T("update.running", target.DriveLetterOrMount));
            Console.WriteLine();
        }

        var result = await orchestrator.RunProtectedAsync(
            () => orchestrator.UpdateAsync(target, cmd.DryRun, CreateProgressHandler(cmd.JsonOutput), ct),
            reason => AcceptsRisk(cmd, reason));
        if (cmd.JsonOutput)
        {
            Console.WriteLine(JsonSerializer.Serialize(result));
        }
        else if (result.Success)
        {
            Console.WriteLine();
            ConsoleRenderer.WriteSuccess(result.Message);
        }
        else
        {
            Console.WriteLine();
            ConsoleRenderer.WriteError(loc.T("update.failed", target.DriveLetterOrMount, result.Message));
            WriteRiskHint(cmd, result);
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
            ConsoleRenderer.WriteWarning(loc.T("images.list.empty"));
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
            ConsoleRenderer.WriteError(loc.T("cli.error.missing_file"));
            return 1;
        }

        if (!cmd.JsonOutput)
        {
            ConsoleRenderer.WriteInfo(loc.T("images.add.running", drive.DriveLetterOrMount));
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
            ConsoleRenderer.WriteSuccess(result.Message);
        }
        else
        {
            Console.WriteLine();
            ConsoleRenderer.WriteError(result.Message);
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
            ConsoleRenderer.WriteError(loc.T("cli.error.missing_image"));
            return 1;
        }

        if (!cmd.AutoConfirm)
        {
            var confirm = ui.ReadYesNoOrBack(loc.T("images.remove.confirm", cmd.ImagePath), defaultYes: false, allowBack: false);
            if (confirm != true)
            {
                ConsoleRenderer.WriteWarning(loc.T("images.remove.cancelled"));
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
            ConsoleRenderer.WriteSuccess(result.Message);
        }
        else
        {
            ConsoleRenderer.WriteError(result.Message);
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
            ConsoleRenderer.WriteError(loc.T("cli.error.missing_images_order"));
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
            ConsoleRenderer.WriteSuccess(result.Message);
        }
        else
        {
            ConsoleRenderer.WriteError(result.Message);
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
            ConsoleRenderer.WriteError(loc.T("cli.error.missing_image"));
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
            ConsoleRenderer.WriteSuccess(result.Message);
        }
        else
        {
            ConsoleRenderer.WriteError(result.Message);
        }

        return result.Success ? 0 : (result.ExitCode == 0 ? 1 : result.ExitCode);
    }

    private async Task<int> ExecuteUnattendedListAsync(ParsedCommand cmd, CancellationToken ct)
    {
        var loc = orchestrator.Localization;
        var (drive, exitCode) = await ResolveInstalledDriveAsync(cmd, ct);
        if (drive is null) return exitCode;

        var assignments = await orchestrator.ListUnattendedAsync(drive, ct);
        if (cmd.JsonOutput)
        {
            Console.WriteLine(JsonSerializer.Serialize(assignments));
            return 0;
        }

        if (assignments.Count == 0)
        {
            ConsoleRenderer.WriteWarning(loc.T("unattended.empty"));
            return 0;
        }

        for (int i = 0; i < assignments.Count; i++)
        {
            var a = assignments[i];
            var tpl = string.Join(", ", a.Templates);
            Console.WriteLine($"  {i + 1}. {a.Image}  →  {tpl} (timeout: {a.Timeout}s)");
        }
        return 0;
    }

    private async Task<int> ExecuteUnattendedCreateAsync(ParsedCommand cmd, CancellationToken ct)
    {
        var loc = orchestrator.Localization;
        var (drive, exitCode) = await ResolveInstalledDriveAsync(cmd, ct);
        if (drive is null) return exitCode;

        if (string.IsNullOrWhiteSpace(cmd.ImagePath))
        {
            ConsoleRenderer.WriteError(loc.T("cli.error.missing_image"));
            return 1;
        }

        var profile = new UnattendedProfile
        {
            TargetImagePath = VentoyImageFormats.NormalizeVentoyPath(cmd.ImagePath),
            OsFamily = cmd.UnattendedOsFamily,
            ComputerName = cmd.ComputerName,
            Username = cmd.Username,
            Password = cmd.Password,
            Locale = cmd.Locale,
            KeyboardLayout = cmd.KeyboardLayout,
            TimeZone = cmd.TimeZone,
            ProductKey = cmd.ProductKey,
            BypassWin11Requirements = cmd.BypassWin11Requirements,
            EnableSsh = cmd.EnableSsh,
            SkipOobe = cmd.SkipOobe,
            AutoPartitionDisk = cmd.AutoPartitionDisk,
            TimeoutSeconds = cmd.MenuTimeoutSeconds ?? 10
        };

        var result = await orchestrator.CreateUnattendedAsync(drive, profile, cmd.DryRun, ct);
        if (cmd.JsonOutput)
        {
            Console.WriteLine(JsonSerializer.Serialize(result));
        }
        else if (result.Success)
        {
            ConsoleRenderer.WriteSuccess(result.Message);
            if (result.GeneratedPassword is not null)
            {
                ConsoleRenderer.WriteWarning(loc.T("unattended.generated_password", result.GeneratedPassword));
            }

            if (profile.AutoPartitionDisk && profile.OsFamily >= UnattendedOsFamily.UbuntuAutoinstall)
            {
                ConsoleRenderer.WriteWarning(loc.T("unattended.erases_disk"));
            }
        }
        else
        {
            ConsoleRenderer.WriteError(result.Message);
        }

        return result.Success ? 0 : (result.ExitCode == 0 ? 1 : result.ExitCode);
    }

    private async Task<int> ExecuteUnattendedRemoveAsync(ParsedCommand cmd, CancellationToken ct)
    {
        var loc = orchestrator.Localization;
        var (drive, exitCode) = await ResolveInstalledDriveAsync(cmd, ct);
        if (drive is null) return exitCode;

        if (string.IsNullOrWhiteSpace(cmd.ImagePath))
        {
            ConsoleRenderer.WriteError(loc.T("cli.error.missing_image"));
            return 1;
        }

        var result = await orchestrator.RemoveUnattendedAsync(drive, cmd.ImagePath, deleteScriptFile: true, cmd.DryRun, ct);
        if (cmd.JsonOutput)
        {
            Console.WriteLine(JsonSerializer.Serialize(result));
        }
        else if (result.Success)
        {
            ConsoleRenderer.WriteSuccess(result.Message);
        }
        else
        {
            ConsoleRenderer.WriteError(result.Message);
        }

        return result.Success ? 0 : (result.ExitCode == 0 ? 1 : result.ExitCode);
    }

    private int ExecuteCatalogList(ParsedCommand cmd)
    {
        var items = orchestrator.IsoCatalog.GetCatalog(cmd.CatalogCategory);
        if (cmd.JsonOutput)
        {
            Console.WriteLine(JsonSerializer.Serialize(items));
            return 0;
        }

        foreach (var item in items)
        {
            Console.WriteLine($"  [{item.Category,-12}] {item.Id,-24} {item.Name} ({item.EstimatedSizeMb} MB)");
        }
        return 0;
    }

    private async Task<int> ExecuteCatalogDownloadAsync(ParsedCommand cmd, CancellationToken ct)
    {
        var (drive, exitCode) = await ResolveInstalledDriveAsync(cmd, ct);
        if (drive is null) return exitCode;

        if (cmd.CatalogIds.Count == 0)
        {
            ConsoleRenderer.WriteError("Specify at least one ISO id with --ids <id1,id2>.");
            return 1;
        }

        var req = new CatalogDownloadRequest(
            Drive: drive,
            OrderedCatalogIds: cmd.CatalogIds,
            TargetFolder: cmd.TargetSubFolder ?? "ISO",
            InsertPosition: cmd.CatalogInsertPosition,
            VerifySha256: cmd.VerifySha256,
            DryRun: cmd.DryRun);

        var result = await orchestrator.IsoCatalog.DownloadAndInstallAsync(req, CreateProgressHandler(cmd.JsonOutput), ct);
        if (cmd.JsonOutput) Console.WriteLine(JsonSerializer.Serialize(result));
        else if (result.Success) ConsoleRenderer.WriteSuccess(result.Message);
        else ConsoleRenderer.WriteError(result.Message);

        return result.Success ? 0 : 1;
    }

    private int ExecuteLangList(ParsedCommand cmd)
    {
        var packs = orchestrator.Localization.AvailablePacks;
        if (cmd.JsonOutput)
        {
            var dto = packs.Select(p => new
            {
                p.LocaleCode,
                p.DisplayName,
                p.Author,
                p.Version,
                Format = p.Format.ToString(),
                Active = p.LocaleCode.Equals(orchestrator.Localization.CurrentLocaleCode, StringComparison.OrdinalIgnoreCase)
            });
            Console.WriteLine(JsonSerializer.Serialize(dto));
            return 0;
        }

        foreach (var p in packs)
        {
            var active = p.LocaleCode.Equals(orchestrator.Localization.CurrentLocaleCode, StringComparison.OrdinalIgnoreCase) ? " [ACTIVE]" : "";
            Console.WriteLine($"  {p.LocaleCode,-8} {p.DisplayName,-24} ({p.Format}) by {p.Author}{active}");
        }
        return 0;
    }

    private int ExecuteLangImport(ParsedCommand cmd)
    {
        if (string.IsNullOrWhiteSpace(cmd.SourceFilePath))
        {
            ConsoleRenderer.WriteError("Specify a .json or .crkwtranslation file with --file <path>.");
            return 1;
        }

        Core.Localization.TranslationPack pack;
        try
        {
            pack = orchestrator.Localization.ImportExternalPack(cmd.SourceFilePath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or JsonException or ArgumentException)
        {
            if (cmd.JsonOutput) Console.WriteLine(JsonSerializer.Serialize(OperationResult.Fail(ex.Message)));
            else ConsoleRenderer.WriteError(ex.Message);
            return 1;
        }

        orchestrator.Localization.TrySetLanguage(pack.LocaleCode);
        var msg = orchestrator.Localization.T("lang.imported", pack.DisplayName, pack.LocaleCode);
        if (cmd.JsonOutput) Console.WriteLine(JsonSerializer.Serialize(OperationResult.Ok(msg)));
        else ConsoleRenderer.WriteSuccess(msg);
        return 0;
    }

    private int ExecuteLangExport(ParsedCommand cmd)
    {
        var code = cmd.TranslationCode ?? orchestrator.Localization.CurrentLocaleCode;
        var outPath = cmd.OutputFilePath ?? $"{code}.crkwtranslation";
        string written;
        try
        {
            written = orchestrator.Localization.ExportPack(code, outPath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or KeyNotFoundException)
        {
            if (cmd.JsonOutput) Console.WriteLine(JsonSerializer.Serialize(OperationResult.Fail(ex.Message)));
            else ConsoleRenderer.WriteError(ex.Message);
            return 1;
        }

        if (cmd.JsonOutput) Console.WriteLine(JsonSerializer.Serialize(OperationResult.Ok($"Exported {code} to {written}")));
        else ConsoleRenderer.WriteSuccess($"Exported {code} -> {written}");
        return 0;
    }

    private async Task<int> ExecuteRepairInstallAsync(ParsedCommand cmd, CancellationToken ct)
    {
        var (drive, exitCode) = await ResolveInstalledDriveAsync(cmd, ct);
        if (drive is null) return exitCode;

        var res = await orchestrator.IsoCatalog.InstallBundledItRepairIsoAsync(drive, cmd.DryRun, CreateProgressHandler(cmd.JsonOutput), ct);
        if (res.Success && cmd.IncludeSupportIso)
        {
            res = await orchestrator.IsoCatalog.InstallBundledSupportIsoAsync(drive, cmd.DryRun, CreateProgressHandler(cmd.JsonOutput), ct);
        }

        if (cmd.JsonOutput) Console.WriteLine(JsonSerializer.Serialize(res));
        else if (res.Success) ConsoleRenderer.WriteSuccess(res.Message);
        else ConsoleRenderer.WriteError(res.Message);

        return res.Success ? 0 : 1;
    }

    private async Task<(UsbDriveInfo? Drive, int ExitCode)> ResolveInstalledDriveAsync(ParsedCommand cmd, CancellationToken ct)
    {
        var loc = orchestrator.Localization;
        if (string.IsNullOrWhiteSpace(cmd.DriveTarget))
        {
            return (null, Fail(cmd, loc.T("cli.error.missing_drive"), 1));
        }

        var installed = await orchestrator.GetInstalledDrivesAsync(ct);
        var drive = FindDrive(installed, cmd.DriveTarget);
        if (drive is null)
        {
            return (null, Fail(cmd, loc.T("cli.error.drive_not_found", cmd.DriveTarget), 2));
        }

        return (drive, 0);
    }

    private static ImmediateProgress<OperationProgress> CreateProgressHandler(bool jsonMode) =>
        new(p =>
        {
            if (jsonMode)
            {
                Console.WriteLine(JsonSerializer.Serialize(p));
            }
            else
            {
                ConsoleRenderer.RenderProgressBar(p);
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
