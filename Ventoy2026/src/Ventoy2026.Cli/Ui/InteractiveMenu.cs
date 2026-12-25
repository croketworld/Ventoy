using Ventoy2026.Core.Localization;
using Ventoy2026.Core.Models;
using Ventoy2026.Core.Services;

namespace Ventoy2026.Cli.Ui;

/// <summary>
/// Full interactive console menu and step-by-step installation/update wizard.
/// Every sub-screen provides a "Back" option at the bottom.
/// </summary>
public sealed class InteractiveMenu(VentoyOrchestrator orchestrator, ConsoleRenderer ui, bool dryRun = false)
{
    public async Task RunAsync(CancellationToken ct = default)
    {
        var loc = orchestrator.Localization;

        while (!ct.IsCancellationRequested)
        {
            ui.RenderMainHeader();
            ConsoleRenderer.WriteColored($"  {loc.T("menu.main.header")}", ConsoleColor.Yellow);
            Console.WriteLine();

            ui.RenderOption(1, loc.T("menu.main.install"));
            ui.RenderOption(2, loc.T("menu.main.update"));
            ui.RenderOption(3, loc.T("menu.main.images"));
            ui.RenderOption(4, loc.T("menu.main.unattended"));
            ui.RenderOption(5, loc.T("menu.main.catalog"));
            ui.RenderOption(6, loc.T("menu.main.repair"));
            ui.RenderOption(7, loc.T("menu.main.language"));
            ui.RenderOption(8, loc.T("menu.main.help"));
            ui.RenderOption(9, loc.T("menu.main.exit"));

            var input = ConsoleRenderer.ReadPrompt(loc.T("menu.prompt"));
            if (input == "9")
            {
                Console.WriteLine();
                ConsoleRenderer.WriteInfo(loc.T("menu.bye"));
                return;
            }

            try
            {
                await RunOptionAsync(input, ct);
            }
            catch (DriveDetectionException exception)
            {
                ConsoleRenderer.WriteError(loc.T("drive.detection_failed", exception.Message));
                ui.WaitForEnter();
            }
            catch (Exception exception) when (exception is VentoyConfigurationException or UnauthorizedAccessException or (IOException and not EndOfStreamException))
            {
                ConsoleRenderer.WriteError(exception.Message);
                ui.WaitForEnter();
            }
        }
    }

    private async Task RunOptionAsync(string input, CancellationToken ct)
    {
        var loc = orchestrator.Localization;
        switch (input)
        {
            case "1":
                await RunInstallWizardAsync(ct);
                break;
            case "2":
                await RunUpdateMenuAsync(ct);
                break;
            case "3":
                await RunImagesAndBootMenuAsync(ct);
                break;
            case "4":
                await RunUnattendedMenuAsync(ct);
                break;
            case "5":
                await RunCatalogDownloadMenuAsync(ct);
                break;
            case "6":
                await RunRepairAndSupportMenuAsync(ct);
                break;
            case "7":
                RunLanguageMenu();
                break;
            case "8":
                RunHelpScreen();
                break;
            default:
                ConsoleRenderer.WriteError(loc.T("menu.invalid"));
                await Task.Delay(900, ct);
                break;
        }
    }

    private void RunLanguageMenu()
    {
        var loc = orchestrator.Localization;
        while (true)
        {
            loc.ReloadExternalPacks();
            var packs = loc.AvailablePacks;

            ui.RenderSectionHeader(loc.T("lang.header"));
            for (int i = 0; i < packs.Count; i++)
            {
                var p = packs[i];
                var active = p.LocaleCode.Equals(loc.CurrentLocaleCode, StringComparison.OrdinalIgnoreCase);
                var badge = p.Format == TranslationPackFormat.BuiltIn ? "built-in" : p.Format.ToString();
                ui.RenderOption(i + 1, $"{p.DisplayName} [{p.LocaleCode} · {badge}]", isDefault: active);
            }

            int importIdx = packs.Count + 1;
            Console.WriteLine();
            ui.RenderOption(importIdx, "Import .json / .crkwtranslation", isSecondary: true);
            ui.RenderBackOption(0);

            var choice = ConsoleRenderer.ReadPrompt(loc.T("menu.prompt"));
            if (choice == "0") return;

            if (int.TryParse(choice, out var idx))
            {
                if (idx >= 1 && idx <= packs.Count)
                {
                    loc.TrySetLanguage(packs[idx - 1].LocaleCode);
                    ConsoleRenderer.WriteSuccess(loc.T("lang.changed"));
                    ui.WaitForEnter();
                    return;
                }
                if (idx == importIdx)
                {
                    var path = ConsoleRenderer.ReadPrompt(loc.T("lang.import_prompt"));
                    if (path != "0" && !string.IsNullOrWhiteSpace(path))
                    {
                        Core.Localization.TranslationPack? imported = null;
                        string? importError = null;
                        try
                        {
                            imported = loc.ImportExternalPack(path.Trim('"'));
                        }
                        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or System.Text.Json.JsonException or ArgumentException)
                        {
                            importError = ex.Message;
                        }

                        if (imported is not null)
                        {
                            loc.TrySetLanguage(imported.LocaleCode);
                            ConsoleRenderer.WriteSuccess(loc.T("lang.imported", imported.DisplayName, imported.LocaleCode));
                        }
                        else if (importError is not null)
                        {
                            ConsoleRenderer.WriteError(importError);
                        }

                        ui.WaitForEnter();
                    }
                    continue;
                }
            }

            ConsoleRenderer.WriteError(loc.T("menu.invalid"));
            Thread.Sleep(800);
        }
    }

    private void RunHelpScreen()
    {
        var loc = orchestrator.Localization;
        while (true)
        {
            ui.RenderSectionHeader(loc.T("help.header"));
            Console.WriteLine(loc.T("help.body"));
            ui.RenderBackOption(0);

            var choice = ConsoleRenderer.ReadPrompt(loc.T("menu.prompt"));
            if (choice is "0" or "") return;
        }
    }

    private async Task RunUpdateMenuAsync(CancellationToken ct)
    {
        var loc = orchestrator.Localization;

        while (true)
        {
            ui.RenderSectionHeader(loc.T("update.header"));
            ConsoleRenderer.WriteInfo(loc.T("drive.scanning"));
            var installedDrives = await orchestrator.GetInstalledDrivesAsync(ct);

            ui.RenderSectionHeader(loc.T("update.header"));

            if (installedDrives.Count == 0)
            {
                ConsoleRenderer.WriteWarning(loc.T("drive.none_installed"));
                ui.RenderBackOption(0);
                var backOnly = ConsoleRenderer.ReadPrompt(loc.T("menu.prompt"));
                if (backOnly is "0" or "") return;
                continue;
            }

            Console.WriteLine($"  {loc.T("update.select_hint")}");
            Console.WriteLine();

            var tag = loc.T("drive.installed_tag");
            for (int i = 0; i < installedDrives.Count; i++)
            {
                ui.RenderOption(i + 1, installedDrives[i].GetDisplayLabel(tag));
            }

            // "Actualizar todos" ONLY appears when there is more than one pendrive with Ventoy installed
            int? updateAllIndex = installedDrives.Count > 1 ? installedDrives.Count + 1 : null;
            if (updateAllIndex.HasValue)
            {
                Console.WriteLine();
                ui.RenderOption(updateAllIndex.Value, loc.T("update.all"));
            }

            ui.RenderBackOption(0);

            var input = ConsoleRenderer.ReadPrompt(loc.T("menu.prompt"));
            if (input == "0") return;

            if (!int.TryParse(input, out var selected))
            {
                ConsoleRenderer.WriteError(loc.T("menu.invalid"));
                await Task.Delay(800, ct);
                continue;
            }

            if (updateAllIndex.HasValue && selected == updateAllIndex.Value)
            {
                await ExecuteUpdateAllAsync(installedDrives, ct);
                return;
            }

            if (selected >= 1 && selected <= installedDrives.Count)
            {
                await ExecuteUpdateSingleAsync(installedDrives[selected - 1], ct);
                return;
            }

            ConsoleRenderer.WriteError(loc.T("menu.invalid"));
            await Task.Delay(800, ct);
        }
    }

    private async Task ExecuteUpdateSingleAsync(UsbDriveInfo drive, CancellationToken ct)
    {
        var loc = orchestrator.Localization;
        ui.RenderSectionHeader(loc.T("update.header"));
        ConsoleRenderer.WriteInfo(loc.T("update.running", drive.DriveLetterOrMount));
        Console.WriteLine();

        var progress = new ImmediateProgress<OperationProgress>(ConsoleRenderer.RenderProgressBar);
        var result = await orchestrator.RunProtectedAsync(() => orchestrator.UpdateAsync(drive, dryRun, progress, ct), ui.AskAboutProtection);

        Console.WriteLine();
        if (result.Success) ConsoleRenderer.WriteSuccess(result.Message);
        else ConsoleRenderer.WriteError(loc.T("update.failed", drive.DriveLetterOrMount, result.Message));

        ui.WaitForEnter();
    }

    private async Task ExecuteUpdateAllAsync(IReadOnlyList<UsbDriveInfo> drives, CancellationToken ct)
    {
        var loc = orchestrator.Localization;
        ui.RenderSectionHeader(loc.T("update.header"));

        var allOk = true;
        for (int i = 0; i < drives.Count; i++)
        {
            var d = drives[i];
            Console.WriteLine();
            ConsoleRenderer.WriteInfo(loc.T("update.running_all", drives.Count, i + 1, drives.Count, d.DriveLetterOrMount));
            var progress = new ImmediateProgress<OperationProgress>(ConsoleRenderer.RenderProgressBar);
            var res = await orchestrator.RunProtectedAsync(() => orchestrator.UpdateAsync(d, dryRun, progress, ct), ui.AskAboutProtection);
            if (!res.Success)
            {
                allOk = false;
                ConsoleRenderer.WriteError(loc.T("update.failed", d.DriveLetterOrMount, res.Message));
            }
        }

        Console.WriteLine();
        if (allOk) ConsoleRenderer.WriteSuccess(loc.T("update.all_success", drives.Count));
        ui.WaitForEnter();
    }

    /// <summary>
    /// 7-step Install Wizard with full back-navigation between every step.
    /// </summary>
    private async Task RunInstallWizardAsync(CancellationToken ct)
    {
        var loc = orchestrator.Localization;

        UsbDriveInfo? selectedDrive = null;
        var partitionStyle = PartitionStyle.Mbr;
        var fileSystem = FileSystemType.ExFat;
        var clusterSize = ClusterSizeOption.Default;
        long reservedSpaceMb = 0;

        int step = 1;
        while (step >= 1 && step <= 7)
        {
            switch (step)
            {
                case 1:
                {
                    var picked = await Step1SelectDriveAsync(ct);
                    if (picked is null) return; // Back to Main Menu
                    selectedDrive = picked;
                    step = 2;
                    break;
                }

                case 2:
                {
                    var picked = Step2SelectPartitionStyle(partitionStyle);
                    if (picked is null) { step = 1; break; }
                    partitionStyle = picked.Value;
                    step = 3;
                    break;
                }

                case 3:
                {
                    var picked = Step3SelectFileSystem(fileSystem);
                    if (picked is null) { step = 2; break; }
                    fileSystem = picked.Value;
                    step = 4;
                    break;
                }

                case 4:
                {
                    var picked = Step4SelectClusterSize(fileSystem);
                    if (picked is null) { step = 3; break; }
                    clusterSize = picked;
                    step = 5;
                    break;
                }

                case 5:
                {
                    var picked = Step5SelectReservedSpace(selectedDrive!, reservedSpaceMb);
                    if (picked is null) { step = 4; break; }
                    reservedSpaceMb = picked.Value;
                    step = 6;
                    break;
                }

                case 6:
                {
                    var picked = ConfirmFixedOption("install.step6.header", "install.unsupported.align");
                    step = picked ? 7 : 5;
                    break;
                }

                case 7:
                {
                    var options = new InstallOptions
                    {
                        TargetDrive = selectedDrive!,
                        PartitionStyle = partitionStyle,
                        FileSystem = fileSystem,
                        ClusterSize = clusterSize,
                        ReservedSpaceMb = reservedSpaceMb,
                        DryRun = dryRun
                    };

                    var action = await Step7SummaryAndExecuteAsync(options, ct);
                    if (action == Step7Result.Back)
                    {
                        step = 6;
                        break;
                    }
                    return; // Installed or cancelled back to main menu
                }
            }
        }
    }

    private async Task<UsbDriveInfo?> Step1SelectDriveAsync(CancellationToken ct)
    {
        var loc = orchestrator.Localization;

        while (true)
        {
            ui.RenderSectionHeader(loc.T("install.step1.header"));
            var drives = await orchestrator.GetAllDrivesAsync(ct);

            if (drives.Count == 0)
            {
                ConsoleRenderer.WriteWarning(loc.T("drive.none_found"));
                Console.WriteLine();
            }
            else
            {
                var installedTag = loc.T("drive.installed_tag");
                for (int i = 0; i < drives.Count; i++)
                {
                    ui.RenderOption(i + 1, drives[i].GetDisplayLabel(installedTag));
                }
                Console.WriteLine();
            }

            int refreshOption = drives.Count + 1;
            ui.RenderOption(refreshOption, loc.T("menu.refresh"), isSecondary: true);
            ui.RenderBackOption(0);

            var raw = ConsoleRenderer.ReadPrompt(loc.T("menu.prompt"));
            if (raw == "0") return null;

            if (int.TryParse(raw, out var choice))
            {
                if (choice == refreshOption)
                {
                    continue; // Refresh connected drives
                }
                if (choice >= 1 && choice <= drives.Count)
                {
                    return drives[choice - 1];
                }
            }

            ConsoleRenderer.WriteError(loc.T("menu.invalid"));
            await Task.Delay(800, ct);
        }
    }

    private PartitionStyle? Step2SelectPartitionStyle(PartitionStyle current)
    {
        var loc = orchestrator.Localization;
        while (true)
        {
            ui.RenderSectionHeader(loc.T("install.step2.header"));
            ui.RenderOption(1, "MBR", isDefault: true);
            ui.RenderOption(2, "GPT");
            ui.RenderBackOption(0);

            var raw = ConsoleRenderer.ReadPrompt($"{loc.T("menu.prompt")} [1]");
            if (string.IsNullOrEmpty(raw) || raw == "1") return PartitionStyle.Mbr;
            if (raw == "2") return PartitionStyle.Gpt;
            if (raw == "0") return null;

            ConsoleRenderer.WriteError(loc.T("menu.invalid"));
            Thread.Sleep(700);
        }
    }

    private FileSystemType? Step3SelectFileSystem(FileSystemType current)
    {
        var loc = orchestrator.Localization;
        var available = orchestrator.GetAvailableFileSystems();

        while (true)
        {
            ui.RenderSectionHeader(loc.T("install.step3.header"));
            for (int i = 0; i < available.Count; i++)
            {
                var fs = available[i];
                var label = FormatFileSystemName(fs);
                ui.RenderOption(i + 1, label, isDefault: fs == FileSystemType.ExFat);
            }
            ui.RenderBackOption(0);

            var raw = ConsoleRenderer.ReadPrompt($"{loc.T("menu.prompt")} [1]");
            if (string.IsNullOrEmpty(raw)) return FileSystemType.ExFat;
            if (raw == "0") return null;

            if (int.TryParse(raw, out var idx) && idx >= 1 && idx <= available.Count)
            {
                return available[idx - 1];
            }

            ConsoleRenderer.WriteError(loc.T("menu.invalid"));
            Thread.Sleep(700);
        }
    }

    private ClusterSizeOption? Step4SelectClusterSize(FileSystemType fileSystem)
    {
        var loc = orchestrator.Localization;
        var all = VentoyOrchestrator.GetClusterSizes(fileSystem);
        if (all.Count == 1)
        {
            return ConfirmFixedOption("install.step4.header", "install.cluster.only_default") ? ClusterSizeOption.Default : null;
        }

        while (true)
        {
            ui.RenderSectionHeader(loc.T("install.step4.header"));
            for (int i = 0; i < all.Count; i++)
            {
                var item = all[i];
                var label = item.IsDefault ? loc.T("install.cluster.default") : item.DisplayLabel;
                ui.RenderOption(i + 1, label, isDefault: item.IsDefault);
            }
            ui.RenderBackOption(0);

            var raw = ConsoleRenderer.ReadPrompt($"{loc.T("menu.prompt")} [1]");
            if (string.IsNullOrEmpty(raw)) return ClusterSizeOption.Default;
            if (raw == "0") return null;

            if (int.TryParse(raw, out var idx) && idx >= 1 && idx <= all.Count)
            {
                return all[idx - 1];
            }

            ConsoleRenderer.WriteError(loc.T("menu.invalid"));
            Thread.Sleep(700);
        }
    }

    private long? Step5SelectReservedSpace(UsbDriveInfo drive, long currentMb)
    {
        var loc = orchestrator.Localization;

        while (true)
        {
            ui.RenderSectionHeader(loc.T("install.step5.header"));
            ui.RenderBackOption(0);

            var answer = ui.ReadYesNoOrBack(loc.T("install.reserve.prompt"), defaultYes: false, allowBack: true);
            if (answer is null) return null; // Back to Step 4
            if (answer == false) return 0;

            // User chose Yes -> ask size (e.g. 1gb or 512mb)
            var maxAvailableMb = Math.Max(0, (drive.SizeBytes / (1024 * 1024)) - 64);
            while (true)
            {
                var sizeRaw = ConsoleRenderer.ReadPrompt(loc.T("install.reserve.size_prompt"));
                if (sizeRaw == "0") break;

                if (!SpaceSizeParser.TryParseToMegabytes(sizeRaw, out var mb))
                {
                    ConsoleRenderer.WriteError(loc.T("install.reserve.invalid"));
                    continue;
                }

                if (drive.SizeBytes > 0 && mb > maxAvailableMb)
                {
                    ConsoleRenderer.WriteError(loc.T("install.reserve.too_large", drive.FormattedSize));
                    continue;
                }

                return mb;
            }
        }
    }

    /// <summary>Explains a step where there is nothing to choose.</summary>
    /// <param name="header">Key of the header.</param>
    /// <param name="explanation">Key of the explanation.</param>
    /// <returns>Whether the user wants to go on instead of going back.</returns>
    private bool ConfirmFixedOption(string header, string explanation)
    {
        var loc = orchestrator.Localization;
        ui.RenderSectionHeader(loc.T(header));
        ConsoleRenderer.WriteInfo(loc.T(explanation));
        return ConsoleRenderer.ReadPrompt(loc.T("install.press_enter")) != "0";
    }

    private enum Step7Result { Back, Completed, Cancelled }

    private async Task<Step7Result> Step7SummaryAndExecuteAsync(InstallOptions options, CancellationToken ct)
    {
        var loc = orchestrator.Localization;

        while (true)
        {
            ui.RenderSectionHeader(loc.T("install.step7.header"));

            var clusterLabel = options.ClusterSize.IsDefault
                ? loc.T("install.cluster.default")
                : options.ClusterSize.DisplayLabel;
            var reserveLabel = options.ReservedSpaceMb > 0
                ? SpaceSizeParser.FormatMegabytes(options.ReservedSpaceMb)
                : loc.T("install.reserve.none");

            Console.WriteLine($"  {loc.T("install.summary.drive"),-28}: {options.TargetDrive.DriveLetterOrMount} - {options.TargetDrive.Name} ({options.TargetDrive.FormattedSize})");
            Console.WriteLine($"  {loc.T("install.summary.partition"),-28}: {options.PartitionStyle.ToString().ToUpperInvariant()}");
            Console.WriteLine($"  {loc.T("install.summary.fs"),-28}: {FormatFileSystemName(options.FileSystem)}");
            Console.WriteLine($"  {loc.T("install.summary.cluster"),-28}: {clusterLabel}");
            Console.WriteLine($"  {loc.T("install.summary.reserve"),-28}: {reserveLabel}");
            Console.WriteLine($"  {loc.T("install.summary.align4k"),-28}: {(options.AlignPartition4Kb ? loc.T("install.yes") : loc.T("install.no"))}");
            Console.WriteLine();

            ui.RenderOption(1, loc.T("install.summary.action_install"));
            ui.RenderBackOption(0);

            var raw = ConsoleRenderer.ReadPrompt(loc.T("menu.prompt"));
            if (raw == "0") return Step7Result.Back;

            if (raw != "1")
            {
                ConsoleRenderer.WriteError(loc.T("menu.invalid"));
                await Task.Delay(700, ct);
                continue;
            }

            // Double Y/N Confirmation
            Console.WriteLine();
            ConsoleRenderer.WriteWarning(loc.T("install.confirm1", options.TargetDrive.DriveLetterOrMount));
            var c1 = ui.ReadYesNoOrBack("(Y/N) [N]", defaultYes: false, allowBack: false);
            if (c1 != true)
            {
                ConsoleRenderer.WriteWarning(loc.T("install.cancelled"));
                ui.WaitForEnter();
                return Step7Result.Cancelled;
            }

            Console.WriteLine();
            ConsoleRenderer.WriteWarning(loc.T("install.confirm2", options.TargetDrive.DriveLetterOrMount));
            var c2 = ui.ReadYesNoOrBack("(Y/N) [N]", defaultYes: false, allowBack: false);
            if (c2 != true)
            {
                ConsoleRenderer.WriteWarning(loc.T("install.cancelled"));
                ui.WaitForEnter();
                return Step7Result.Cancelled;
            }

            Console.WriteLine();
            ConsoleRenderer.WriteInfo(loc.T("install.running", options.TargetDrive.DriveLetterOrMount));
            Console.WriteLine();

            var progress = new ImmediateProgress<OperationProgress>(ConsoleRenderer.RenderProgressBar);
            var result = await orchestrator.RunProtectedAsync(() => orchestrator.InstallAsync(options, progress, ct), ui.AskAboutProtection);

            Console.WriteLine();
            if (result.Success) ConsoleRenderer.WriteSuccess(result.Message);
            else ConsoleRenderer.WriteError(loc.T("install.failed", options.TargetDrive.DriveLetterOrMount, result.Message));

            ui.WaitForEnter();
            return Step7Result.Completed;
        }
    }

    // =========================================================================
    // PHASE 2: Bootable Images (.iso/.wim/.img/.vhd/.vhdx/.efi) & Ventoy Boot Menu Order
    // =========================================================================

    private async Task RunImagesAndBootMenuAsync(CancellationToken ct)
    {
        var loc = orchestrator.Localization;

        while (true)
        {
            ui.RenderSectionHeader(loc.T("images.select_drive.header"));
            var installedDrives = await orchestrator.GetInstalledDrivesAsync(ct);

            if (installedDrives.Count == 0)
            {
                ConsoleRenderer.WriteWarning(loc.T("drive.none_installed"));
                Console.WriteLine();
            }
            else
            {
                Console.WriteLine($"  {loc.T("images.select_drive.hint")}");
                Console.WriteLine();
                var tag = loc.T("drive.installed_tag");
                for (int i = 0; i < installedDrives.Count; i++)
                {
                    ui.RenderOption(i + 1, installedDrives[i].GetDisplayLabel(tag));
                }
                Console.WriteLine();
            }

            int refreshOption = installedDrives.Count + 1;
            ui.RenderOption(refreshOption, loc.T("menu.refresh"), isSecondary: true);
            ui.RenderBackOption(0);

            var raw = ConsoleRenderer.ReadPrompt(loc.T("menu.prompt"));
            if (raw == "0") return;

            if (int.TryParse(raw, out var idx))
            {
                if (idx == refreshOption) continue;
                if (idx >= 1 && idx <= installedDrives.Count)
                {
                    await RunDriveImageHubAsync(installedDrives[idx - 1], ct);
                    continue;
                }
            }

            ConsoleRenderer.WriteError(loc.T("menu.invalid"));
            await Task.Delay(800, ct);
        }
    }

    private async Task RunDriveImageHubAsync(UsbDriveInfo drive, CancellationToken ct)
    {
        var loc = orchestrator.Localization;

        while (true)
        {
            ui.RenderSectionHeader(loc.T("images.hub.header", drive.DriveLetterOrMount));
            ui.RenderOption(1, loc.T("images.hub.list"));
            ui.RenderOption(2, loc.T("images.hub.add"));
            ui.RenderOption(3, loc.T("images.hub.order"));
            ui.RenderOption(4, loc.T("images.hub.remove"));
            ui.RenderOption(5, loc.T("images.hub.json"));
            ui.RenderBackOption(0);

            var raw = ConsoleRenderer.ReadPrompt(loc.T("menu.prompt"));
            switch (raw)
            {
                case "0":
                    return;
                case "1":
                    await ShowDriveImagesScreenAsync(drive, ct);
                    break;
                case "2":
                    await RunAddImageFlowAsync(drive, ct);
                    break;
                case "3":
                    await RunBootMenuOrderEditorAsync(drive, ct);
                    break;
                case "4":
                    await RunRemoveImageFlowAsync(drive, ct);
                    break;
                case "5":
                    await ShowVentoyJsonPreviewScreenAsync(drive, ct);
                    break;
                default:
                    ConsoleRenderer.WriteError(loc.T("menu.invalid"));
                    await Task.Delay(700, ct);
                    break;
            }
        }
    }

    private async Task ShowDriveImagesScreenAsync(UsbDriveInfo drive, CancellationToken ct)
    {
        var loc = orchestrator.Localization;
        while (true)
        {
            ui.RenderSectionHeader(loc.T("images.list.header", drive.DriveLetterOrMount));
            var images = await orchestrator.ListImagesAsync(drive, ct);

            if (images.Count == 0)
            {
                ConsoleRenderer.WriteWarning(loc.T("images.list.empty"));
            }
            else
            {
                var defTag = loc.T("images.list.default_tag");
                foreach (var img in images)
                {
                    Console.Write("  ");
                    ConsoleRenderer.WriteInline($"#{img.OrderIndex,-2} ", ConsoleColor.Cyan);
                    ConsoleRenderer.WriteInline(img.DisplayName, ConsoleColor.White);
                    ConsoleRenderer.WriteInline($"  [{img.FormattedSize}]", ConsoleColor.DarkGray);
                    if (img.IsDefault)
                    {
                        ConsoleRenderer.WriteInline($"  ★ {defTag}", ConsoleColor.Green);
                    }
                    Console.WriteLine();
                }
            }

            ui.RenderBackOption(0);
            var raw = ConsoleRenderer.ReadPrompt(loc.T("menu.prompt"));
            if (raw is "0" or "") return;
        }
    }

    private async Task RunAddImageFlowAsync(UsbDriveInfo drive, CancellationToken ct)
    {
        var loc = orchestrator.Localization;
        ui.RenderSectionHeader(loc.T("images.add.header", drive.DriveLetterOrMount));
        ui.RenderBackOption(0);

        var filePath = ConsoleRenderer.ReadPrompt(loc.T("images.add.path_prompt"));
        if (string.IsNullOrWhiteSpace(filePath) || filePath == "0") return;

        var subFolder = ConsoleRenderer.ReadPrompt(loc.T("images.add.folder_prompt"));
        if (subFolder == "0") return;

        var alias = ConsoleRenderer.ReadPrompt(loc.T("images.add.alias_prompt"));
        if (alias == "0") return;

        Console.WriteLine();
        ConsoleRenderer.WriteInfo(loc.T("images.add.running", drive.DriveLetterOrMount));
        Console.WriteLine();

        var progress = new ImmediateProgress<OperationProgress>(ConsoleRenderer.RenderProgressBar);
        var result = await orchestrator.AddImageAsync(
            drive,
            filePath,
            string.IsNullOrWhiteSpace(subFolder) ? null : subFolder,
            string.IsNullOrWhiteSpace(alias) ? null : alias,
            dryRun,
            progress,
            ct);

        Console.WriteLine();
        if (result.Success) ConsoleRenderer.WriteSuccess(result.Message);
        else ConsoleRenderer.WriteError(result.Message);

        ui.WaitForEnter();
    }

    private async Task RunBootMenuOrderEditorAsync(UsbDriveInfo drive, CancellationToken ct)
    {
        var loc = orchestrator.Localization;
        var images = (await orchestrator.ListImagesAsync(drive, ct)).ToList();
        var config = await orchestrator.LoadBootMenuConfigAsync(drive, ct);

        // Synchronize config.ImageOrder with all discovered images on the drive
        var workingOrder = images.Select(i => i.RelativePath).ToList();
        var dirty = false;

        while (true)
        {
            ui.RenderSectionHeader(loc.T("menu_order.header", drive.DriveLetterOrMount));

            var modeText = config.DefaultMenuMode == VentoyMenuMode.TreeView
                ? loc.T("menu_order.mode_tree")
                : loc.T("menu_order.mode_list");
            var timeoutText = config.MenuTimeoutSeconds > 0
                ? $"{config.MenuTimeoutSeconds}s"
                : loc.T("menu_order.timeout_disabled");
            var defaultText = string.IsNullOrWhiteSpace(config.DefaultImage)
                ? loc.T("menu_order.default_first")
                : config.DefaultImage;

            ConsoleRenderer.WriteInfo(loc.T("menu_order.settings_line", modeText, timeoutText, defaultText));
            Console.WriteLine();

            if (workingOrder.Count == 0)
            {
                ConsoleRenderer.WriteWarning(loc.T("images.list.empty"));
                ui.RenderBackOption(0);
                var back = ConsoleRenderer.ReadPrompt(loc.T("menu.prompt"));
                if (back is "0" or "") return;
                continue;
            }

            var defTag = loc.T("images.list.default_tag");
            for (int i = 0; i < workingOrder.Count; i++)
            {
                var path = workingOrder[i];
                var meta = images.FirstOrDefault(x => x.RelativePath.Equals(path, StringComparison.OrdinalIgnoreCase));
                config.Aliases.TryGetValue(path, out var alias);
                var isDef = !string.IsNullOrWhiteSpace(config.DefaultImage) &&
                            config.DefaultImage.Equals(path, StringComparison.OrdinalIgnoreCase);

                Console.Write("  ");
                ConsoleRenderer.WriteInline($"#{i + 1,-2} ", ConsoleColor.Cyan);
                ConsoleRenderer.WriteInline(string.IsNullOrWhiteSpace(alias) ? path : $"{alias} ({path})", ConsoleColor.White);
                if (meta is not null)
                {
                    ConsoleRenderer.WriteInline($"  [{meta.FormattedSize}]", ConsoleColor.DarkGray);
                }
                if (isDef)
                {
                    ConsoleRenderer.WriteInline($"  ★ {defTag}", ConsoleColor.Green);
                }
                Console.WriteLine();
            }

            Console.WriteLine();
            ui.RenderOption(1, loc.T("menu_order.action_up"));
            ui.RenderOption(2, loc.T("menu_order.action_down"));
            ui.RenderOption(3, loc.T("menu_order.action_top"));
            ui.RenderOption(4, loc.T("menu_order.action_default"));
            ui.RenderOption(5, loc.T("menu_order.action_alias"));
            ui.RenderOption(6, loc.T("menu_order.action_timeout"));
            ui.RenderOption(7, loc.T("menu_order.action_mode"));
            ui.RenderOption(8, loc.T("menu_order.action_save") + (dirty ? " *" : string.Empty));
            ui.RenderBackOption(0);

            var raw = ConsoleRenderer.ReadPrompt(loc.T("menu.prompt"));
            if (raw == "0") return;

            switch (raw)
            {
                case "1": // Move up
                {
                    var idx = PromptImageIndex(workingOrder.Count);
                    if (idx.HasValue && idx.Value > 0)
                    {
                        (workingOrder[idx.Value - 1], workingOrder[idx.Value]) = (workingOrder[idx.Value], workingOrder[idx.Value - 1]);
                        dirty = true;
                    }
                    break;
                }
                case "2": // Move down
                {
                    var idx = PromptImageIndex(workingOrder.Count);
                    if (idx.HasValue && idx.Value < workingOrder.Count - 1)
                    {
                        (workingOrder[idx.Value + 1], workingOrder[idx.Value]) = (workingOrder[idx.Value], workingOrder[idx.Value + 1]);
                        dirty = true;
                    }
                    break;
                }
                case "3": // Move to top (#1)
                {
                    var idx = PromptImageIndex(workingOrder.Count);
                    if (idx.HasValue && idx.Value > 0)
                    {
                        var item = workingOrder[idx.Value];
                        workingOrder.RemoveAt(idx.Value);
                        workingOrder.Insert(0, item);
                        dirty = true;
                    }
                    break;
                }
                case "4": // Set default boot image
                {
                    var idx = PromptImageIndex(workingOrder.Count);
                    if (idx.HasValue)
                    {
                        config.DefaultImage = workingOrder[idx.Value];
                        dirty = true;
                    }
                    break;
                }
                case "5": // Edit alias
                {
                    var idx = PromptImageIndex(workingOrder.Count);
                    if (idx.HasValue)
                    {
                        var targetPath = workingOrder[idx.Value];
                        var newAlias = ConsoleRenderer.ReadPrompt(loc.T("menu_order.alias_prompt", targetPath));
                        if (string.IsNullOrWhiteSpace(newAlias))
                        {
                            config.Aliases.Remove(targetPath);
                        }
                        else
                        {
                            config.Aliases[targetPath] = newAlias.Trim();
                        }
                        dirty = true;
                    }
                    break;
                }
                case "6": // Timeout
                {
                    var secRaw = ConsoleRenderer.ReadPrompt(loc.T("menu_order.timeout_prompt"));
                    if (int.TryParse(secRaw, out var seconds) && seconds >= 0)
                    {
                        config.MenuTimeoutSeconds = seconds;
                        dirty = true;
                    }
                    else
                    {
                        ConsoleRenderer.WriteError(loc.T("menu.invalid"));
                        await Task.Delay(700, ct);
                    }
                    break;
                }
                case "7": // Toggle ListView / TreeView
                {
                    config.DefaultMenuMode = config.DefaultMenuMode == VentoyMenuMode.ListView
                        ? VentoyMenuMode.TreeView
                        : VentoyMenuMode.ListView;
                    dirty = true;
                    break;
                }
                case "8": // Save to /ventoy/ventoy.json
                {
                    config.ImageOrder = [.. workingOrder];
                    var res = await orchestrator.SaveBootMenuConfigAsync(drive, config, dryRun, ct);
                    Console.WriteLine();
                    if (res.Success)
                    {
                        dirty = false;
                        ConsoleRenderer.WriteSuccess(res.Message);
                    }
                    else
                    {
                        ConsoleRenderer.WriteError(res.Message);
                    }
                    ui.WaitForEnter();
                    break;
                }
                default:
                    ConsoleRenderer.WriteError(loc.T("menu.invalid"));
                    await Task.Delay(700, ct);
                    break;
            }
        }
    }

    private int? PromptImageIndex(int count)
    {
        var loc = orchestrator.Localization;
        var raw = ConsoleRenderer.ReadPrompt($"{loc.T("menu_order.pick_image")} (1-{count}, 0 = {loc.T("menu.back")})");
        if (int.TryParse(raw, out var num) && num >= 1 && num <= count)
        {
            return num - 1;
        }
        return null;
    }

    private async Task RunRemoveImageFlowAsync(UsbDriveInfo drive, CancellationToken ct)
    {
        var loc = orchestrator.Localization;
        while (true)
        {
            ui.RenderSectionHeader(loc.T("images.remove.header", drive.DriveLetterOrMount));
            var images = await orchestrator.ListImagesAsync(drive, ct);

            if (images.Count == 0)
            {
                ConsoleRenderer.WriteWarning(loc.T("images.list.empty"));
                ui.RenderBackOption(0);
                var back = ConsoleRenderer.ReadPrompt(loc.T("menu.prompt"));
                if (back is "0" or "") return;
                continue;
            }

            for (int i = 0; i < images.Count; i++)
            {
                ui.RenderOption(i + 1, $"{images[i].RelativePath} ({images[i].FormattedSize})");
            }
            ui.RenderBackOption(0);

            var raw = ConsoleRenderer.ReadPrompt(loc.T("menu.prompt"));
            if (raw == "0") return;

            if (int.TryParse(raw, out var idx) && idx >= 1 && idx <= images.Count)
            {
                var selected = images[idx - 1];
                var confirm = ui.ReadYesNoOrBack(loc.T("images.remove.confirm", selected.RelativePath), defaultYes: false, allowBack: false);
                if (confirm != true)
                {
                    ConsoleRenderer.WriteWarning(loc.T("images.remove.cancelled"));
                    ui.WaitForEnter();
                    return;
                }

                var res = await orchestrator.RemoveImageAsync(drive, selected.RelativePath, dryRun, ct);
                if (res.Success) ConsoleRenderer.WriteSuccess(res.Message);
                else ConsoleRenderer.WriteError(res.Message);
                ui.WaitForEnter();
                return;
            }

            ConsoleRenderer.WriteError(loc.T("menu.invalid"));
            await Task.Delay(700, ct);
        }
    }

    private async Task ShowVentoyJsonPreviewScreenAsync(UsbDriveInfo drive, CancellationToken ct)
    {
        var loc = orchestrator.Localization;
        ui.RenderSectionHeader(loc.T("menu_order.json_header", drive.DriveLetterOrMount));
        var config = await orchestrator.LoadBootMenuConfigAsync(drive, ct);
        Console.WriteLine(orchestrator.BuildVentoyJsonPreview(config));
        ui.RenderBackOption(0);
        ConsoleRenderer.ReadPrompt(loc.T("menu.prompt"));
    }

    // =========================================================================
    // PHASE 4: Unattended OS Installations (auto_install + /ventoy/scripts/)
    // =========================================================================

    private async Task RunUnattendedMenuAsync(CancellationToken ct)
    {
        var loc = orchestrator.Localization;

        while (true)
        {
            ui.RenderSectionHeader(loc.T("menu.main.unattended").ToUpperInvariant());
            var installedDrives = await orchestrator.GetInstalledDrivesAsync(ct);

            if (installedDrives.Count == 0)
            {
                ConsoleRenderer.WriteWarning(loc.T("drive.none_installed"));
                Console.WriteLine();
            }
            else
            {
                Console.WriteLine($"  {loc.T("images.select_drive.hint")}");
                Console.WriteLine();
                var tag = loc.T("drive.installed_tag");
                for (int i = 0; i < installedDrives.Count; i++)
                {
                    ui.RenderOption(i + 1, installedDrives[i].GetDisplayLabel(tag));
                }
                Console.WriteLine();
            }

            int refreshOption = installedDrives.Count + 1;
            ui.RenderOption(refreshOption, loc.T("menu.refresh"), isSecondary: true);
            ui.RenderBackOption(0);

            var raw = ConsoleRenderer.ReadPrompt(loc.T("menu.prompt"));
            if (raw == "0") return;

            if (int.TryParse(raw, out var idx))
            {
                if (idx == refreshOption) continue;
                if (idx >= 1 && idx <= installedDrives.Count)
                {
                    await RunDriveUnattendedHubAsync(installedDrives[idx - 1], ct);
                    continue;
                }
            }

            ConsoleRenderer.WriteError(loc.T("menu.invalid"));
            await Task.Delay(700, ct);
        }
    }

    private async Task RunDriveUnattendedHubAsync(UsbDriveInfo drive, CancellationToken ct)
    {
        var loc = orchestrator.Localization;

        while (true)
        {
            ui.RenderSectionHeader(loc.T("unattended.header", drive.DriveLetterOrMount));
            ui.RenderOption(1, loc.T("unattended.hub.list"));
            ui.RenderOption(2, loc.T("unattended.hub.create"));
            ui.RenderOption(3, loc.T("unattended.hub.remove"));
            ui.RenderOption(4, loc.T("images.hub.json"));
            ui.RenderBackOption(0);

            var raw = ConsoleRenderer.ReadPrompt(loc.T("menu.prompt"));
            switch (raw)
            {
                case "0":
                    return;
                case "1":
                    await ShowUnattendedListScreenAsync(drive, ct);
                    break;
                case "2":
                    await RunCreateUnattendedFlowAsync(drive, ct);
                    break;
                case "3":
                    await RunRemoveUnattendedFlowAsync(drive, ct);
                    break;
                case "4":
                    await ShowVentoyJsonPreviewScreenAsync(drive, ct);
                    break;
                default:
                    ConsoleRenderer.WriteError(loc.T("menu.invalid"));
                    await Task.Delay(700, ct);
                    break;
            }
        }
    }

    private async Task ShowUnattendedListScreenAsync(UsbDriveInfo drive, CancellationToken ct)
    {
        var loc = orchestrator.Localization;
        while (true)
        {
            ui.RenderSectionHeader(loc.T("unattended.header", drive.DriveLetterOrMount));
            var items = await orchestrator.ListUnattendedAsync(drive, ct);

            if (items.Count == 0)
            {
                ConsoleRenderer.WriteWarning(loc.T("unattended.empty"));
            }
            else
            {
                for (int i = 0; i < items.Count; i++)
                {
                    Console.Write("  ");
                    ConsoleRenderer.WriteInline($"#{i + 1,-2} ", ConsoleColor.Cyan);
                    ConsoleRenderer.WriteInline(items[i].Image, ConsoleColor.White);
                    ConsoleRenderer.WriteInline($"  →  {string.Join(", ", items[i].Templates)}", ConsoleColor.Green);
                    ConsoleRenderer.WriteInline($"  (timeout: {items[i].Timeout}s)", ConsoleColor.DarkGray);
                    Console.WriteLine();
                }
            }

            ui.RenderBackOption(0);
            var raw = ConsoleRenderer.ReadPrompt(loc.T("menu.prompt"));
            if (raw is "0" or "") return;
        }
    }

    private async Task RunCreateUnattendedFlowAsync(UsbDriveInfo drive, CancellationToken ct)
    {
        var loc = orchestrator.Localization;
        var images = await orchestrator.ListImagesAsync(drive, ct);

        ui.RenderSectionHeader(loc.T("unattended.header", drive.DriveLetterOrMount));
        if (images.Count == 0)
        {
            ConsoleRenderer.WriteWarning(loc.T("images.list.empty"));
            ui.RenderBackOption(0);
            ConsoleRenderer.ReadPrompt(loc.T("menu.prompt"));
            return;
        }

        Console.WriteLine($"  {loc.T("unattended.pick_iso")}");
        Console.WriteLine();
        for (int i = 0; i < images.Count; i++)
        {
            ui.RenderOption(i + 1, $"{images[i].RelativePath} ({images[i].FormattedSize})");
        }
        ui.RenderBackOption(0);

        var isoRaw = ConsoleRenderer.ReadPrompt(loc.T("menu.prompt"));
        if (isoRaw == "0") return;
        if (!int.TryParse(isoRaw, out var isoIdx) || isoIdx < 1 || isoIdx > images.Count)
        {
            ConsoleRenderer.WriteError(loc.T("menu.invalid"));
            await Task.Delay(700, ct);
            return;
        }
        var selectedIso = images[isoIdx - 1];

        ui.RenderSectionHeader(loc.T("unattended.header", drive.DriveLetterOrMount));
        Console.WriteLine($"  {loc.T("unattended.pick_os")}");
        Console.WriteLine();
        ui.RenderOption(1, "Windows 11 (autounattend.xml)", isDefault: true);
        ui.RenderOption(2, "Windows 10 (autounattend.xml)");
        ui.RenderOption(3, "Ubuntu Autoinstall (cloud-init user-data)");
        ui.RenderOption(4, "Debian Preseed (preseed.cfg)");
        ui.RenderOption(5, "Fedora / RHEL Kickstart (ks.cfg)");
        ui.RenderBackOption(0);

        var osRaw = ConsoleRenderer.ReadPrompt($"{loc.T("menu.prompt")} [1]");
        if (osRaw == "0") return;
        var osFamily = osRaw switch
        {
            "" or "1" => UnattendedOsFamily.Windows11,
            "2" => UnattendedOsFamily.Windows10,
            "3" => UnattendedOsFamily.UbuntuAutoinstall,
            "4" => UnattendedOsFamily.DebianPreseed,
            "5" => UnattendedOsFamily.FedoraKickstart,
            _ => UnattendedOsFamily.Windows11
        };

        var defaultLocale = loc.CurrentLanguage == AppLanguage.Spanish ? "es-ES" : "en-GB";
        var defaultKb = loc.CurrentLanguage == AppLanguage.Spanish ? "es" : "gb";

        var hostname = ConsoleRenderer.ReadPrompt(loc.T("unattended.prompt_host"));
        if (string.IsNullOrWhiteSpace(hostname)) hostname = "CROKET-PC";

        var username = ConsoleRenderer.ReadPrompt(loc.T("unattended.prompt_user"));
        if (string.IsNullOrWhiteSpace(username)) username = "croket";

        var password = ConsoleRenderer.ReadPrompt(loc.T("unattended.prompt_pass"));

        var locale = ConsoleRenderer.ReadPrompt(loc.T("unattended.prompt_locale"));
        if (string.IsNullOrWhiteSpace(locale)) locale = defaultLocale;

        var kb = ConsoleRenderer.ReadPrompt(loc.T("unattended.prompt_kb"));
        if (string.IsNullOrWhiteSpace(kb)) kb = defaultKb;

        string? productKey = null;
        bool bypassWin11 = true;
        bool enableSsh = true;

        if (osFamily is UnattendedOsFamily.Windows11 or UnattendedOsFamily.Windows10)
        {
            var pk = ConsoleRenderer.ReadPrompt(loc.T("unattended.prompt_key"));
            if (!string.IsNullOrWhiteSpace(pk)) productKey = pk;

            if (osFamily == UnattendedOsFamily.Windows11)
            {
                var bp = ui.ReadYesNoOrBack(loc.T("unattended.prompt_bypass"), defaultYes: true, allowBack: true);
                if (bp is null) return;
                bypassWin11 = bp.Value;
            }
        }
        else
        {
            var ssh = ui.ReadYesNoOrBack(loc.T("unattended.prompt_ssh"), defaultYes: true, allowBack: true);
            if (ssh is null) return;
            enableSsh = ssh.Value;
        }

        var profile = new UnattendedProfile
        {
            TargetImagePath = selectedIso.RelativePath,
            OsFamily = osFamily,
            ComputerName = hostname,
            Username = username,
            Password = password,
            Locale = locale,
            KeyboardLayout = kb,
            ProductKey = productKey,
            BypassWin11Requirements = bypassWin11,
            EnableSsh = enableSsh
        };

        var result = await orchestrator.CreateUnattendedAsync(drive, profile, dryRun, ct);
        Console.WriteLine();
        if (result.Success) ConsoleRenderer.WriteSuccess(result.Message);
        else ConsoleRenderer.WriteError(result.Message);
        if (result.GeneratedPassword is not null)
        {
            ConsoleRenderer.WriteWarning(loc.T("unattended.generated_password", result.GeneratedPassword));
        }

        if (result.Success && osFamily >= UnattendedOsFamily.UbuntuAutoinstall)
        {
            ConsoleRenderer.WriteWarning(loc.T("unattended.erases_disk"));
        }

        ui.WaitForEnter();
    }

    private async Task RunRemoveUnattendedFlowAsync(UsbDriveInfo drive, CancellationToken ct)
    {
        var loc = orchestrator.Localization;
        while (true)
        {
            ui.RenderSectionHeader(loc.T("unattended.header", drive.DriveLetterOrMount));
            var items = await orchestrator.ListUnattendedAsync(drive, ct);

            if (items.Count == 0)
            {
                ConsoleRenderer.WriteWarning(loc.T("unattended.empty"));
                ui.RenderBackOption(0);
                var back = ConsoleRenderer.ReadPrompt(loc.T("menu.prompt"));
                if (back is "0" or "") return;
                continue;
            }

            for (int i = 0; i < items.Count; i++)
            {
                ui.RenderOption(i + 1, $"{items[i].Image} → {string.Join(", ", items[i].Templates)}");
            }
            ui.RenderBackOption(0);

            var raw = ConsoleRenderer.ReadPrompt(loc.T("menu.prompt"));
            if (raw == "0") return;

            if (int.TryParse(raw, out var idx) && idx >= 1 && idx <= items.Count)
            {
                var res = await orchestrator.RemoveUnattendedAsync(drive, items[idx - 1].Image, deleteScriptFile: true, dryRun, ct);
                if (res.Success) ConsoleRenderer.WriteSuccess(res.Message);
                else ConsoleRenderer.WriteError(res.Message);
                ui.WaitForEnter();
                return;
            }

            ConsoleRenderer.WriteError(loc.T("menu.invalid"));
            await Task.Delay(700, ct);
        }
    }

    // =========================================================================
    // PHASE 5A: Official OS ISO Catalog Downloader
    // =========================================================================

    /// <summary>Asks for one of the drives with Ventoy, also when there is only one.</summary>
    /// <param name="ct">Cancellation.</param>
    /// <returns>The drive, or null to go back.</returns>
    private async Task<UsbDriveInfo?> ChooseInstalledDriveAsync(CancellationToken ct)
    {
        var loc = orchestrator.Localization;
        var drives = await orchestrator.GetInstalledDrivesAsync(ct);
        if (drives.Count == 0)
        {
            ConsoleRenderer.WriteWarning(loc.T("drive.none_installed"));
            ui.WaitForEnter();
            return null;
        }

        while (true)
        {
            ui.RenderSectionHeader(loc.T("images.select_drive.header"));
            for (var i = 0; i < drives.Count; i++)
            {
                ui.RenderOption(i + 1, drives[i].GetDisplayLabel(loc.T("drive.installed_tag")));
            }

            ui.RenderBackOption(0);
            var raw = ConsoleRenderer.ReadPrompt(loc.T("menu.prompt"));
            if (raw == "0")
            {
                return null;
            }

            if (int.TryParse(raw, out var number) && number >= 1 && number <= drives.Count)
            {
                return drives[number - 1];
            }

            ConsoleRenderer.WriteError(loc.T("menu.invalid"));
        }
    }

    private async Task RunCatalogDownloadMenuAsync(CancellationToken ct)
    {
        var loc = orchestrator.Localization;
        if (await ChooseInstalledDriveAsync(ct) is not { } drive)
        {
            return;
        }

        ui.RenderSectionHeader(loc.T("catalog.header", drive.DriveLetterOrMount));
        var catalog = orchestrator.IsoCatalog.GetCatalog();
        for (int i = 0; i < catalog.Count; i++)
        {
            var c = catalog[i];
            ui.RenderOption(i + 1, $"[{c.Category}] {c.Name} ({c.EstimatedSizeMb} MB)");
        }
        ui.RenderBackOption(0);

        var pick = ConsoleRenderer.ReadPrompt(loc.T("catalog.pick_ids"));
        if (pick is "0" or "") return;

        var selectedIds = new List<string>();
        foreach (var token in pick.Split([',', ' '], StringSplitOptions.RemoveEmptyEntries))
        {
            if (int.TryParse(token, out var idx) && idx >= 1 && idx <= catalog.Count)
                selectedIds.Add(catalog[idx - 1].Id);
        }

        if (selectedIds.Count == 0) return;

        var posInput = ConsoleRenderer.ReadPrompt(loc.T("catalog.pick_pos"));
        var pos = posInput == "1" ? IsoInsertPosition.Top : IsoInsertPosition.Bottom;

        var res = await orchestrator.IsoCatalog.DownloadAndInstallAsync(
            new CatalogDownloadRequest(drive, selectedIds, "ISO", pos, VerifySha256: true, DryRun: dryRun),
            new ImmediateProgress<OperationProgress>(ConsoleRenderer.RenderProgressBar),
            ct);

        Console.WriteLine();
        if (res.Success) ConsoleRenderer.WriteSuccess(res.Message);
        else ConsoleRenderer.WriteError(res.Message);
        ui.WaitForEnter();
    }

    // =========================================================================
    // PHASE 7 & 8: Bundled IT Repair ISO & Bootable Support ISO (F8)
    // =========================================================================

    private async Task RunRepairAndSupportMenuAsync(CancellationToken ct)
    {
        var loc = orchestrator.Localization;
        if (await ChooseInstalledDriveAsync(ct) is not { } drive)
        {
            return;
        }

        while (true)
        {
            ui.RenderSectionHeader(loc.T("repair.header", drive.DriveLetterOrMount));
            ui.RenderOption(1, loc.T("repair.install_it"));
            ui.RenderOption(2, loc.T("repair.install_support"));
            ui.RenderBackOption(0);

            var raw = ConsoleRenderer.ReadPrompt(loc.T("menu.prompt"));
            if (raw == "0") return;

            OperationResult? res = raw switch
            {
                "1" => await orchestrator.IsoCatalog.InstallBundledItRepairIsoAsync(drive, dryRun, new ImmediateProgress<OperationProgress>(ConsoleRenderer.RenderProgressBar), ct),
                "2" => await orchestrator.IsoCatalog.InstallBundledSupportIsoAsync(drive, dryRun, new ImmediateProgress<OperationProgress>(ConsoleRenderer.RenderProgressBar), ct),
                _ => null
            };

            if (res is null) continue;
            Console.WriteLine();
            if (res.Success) ConsoleRenderer.WriteSuccess(res.Message);
            else ConsoleRenderer.WriteError(res.Message);
            ui.WaitForEnter();
        }
    }

    private static string FormatFileSystemName(FileSystemType fs) => fs switch
    {
        FileSystemType.ExFat => "exFAT",
        FileSystemType.Ntfs => "NTFS",
        FileSystemType.Fat32 => "FAT32",
        FileSystemType.Udf => "UDF",
        FileSystemType.Ext4 => "ext4 (Linux)",
        FileSystemType.Ext3 => "ext3 (Linux)",
        FileSystemType.Ext2 => "ext2 (Linux)",
        FileSystemType.Btrfs => "Btrfs (Linux)",
        FileSystemType.Xfs => "XFS (Linux)",
        _ => fs.ToString()
    };
}
