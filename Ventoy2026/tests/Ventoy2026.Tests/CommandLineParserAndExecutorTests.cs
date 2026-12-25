using Ventoy2026.Cli.Cli;
using Ventoy2026.Cli.Ui;
using Ventoy2026.Core.Localization;
using Ventoy2026.Core.Models;
using Ventoy2026.Core.Services;
using Ventoy2026.Core.Services.Installation;
using Xunit;

namespace Ventoy2026.Tests;

public sealed class CommandLineParserAndExecutorTests
{
    [Fact]
    public void Parse_NoArgs_ReturnsInteractiveMode()
    {
        var cmd = CommandLineParser.Parse([]);

        Assert.Equal(CliCommandKind.Interactive, cmd.Kind);
        Assert.Equal(PartitionStyle.Mbr, cmd.PartitionStyle);
        Assert.Equal(FileSystemType.ExFat, cmd.FileSystem);
        Assert.True(cmd.Align4Kb);
    }

    [Fact]
    public void Parse_InstallCommand_MapsAllOptionsCorrectly()
    {
        var cmd = CommandLineParser.Parse([
            "install",
            "--drive", "E:",
            "--partition", "gpt",
            "--fs", "ntfs",
            "--cluster", "64kb",
            "--reserve", "1gb",
            "--align4k", "false",
            "--no-secure-boot",
            "--label", "CroketVentoy",
            "--yes",
            "--dry-run",
            "--json-progress",
            "--lang", "en-GB"
        ]);

        Assert.Equal(CliCommandKind.Install, cmd.Kind);
        Assert.Equal("E:", cmd.DriveTarget);
        Assert.Equal(PartitionStyle.Gpt, cmd.PartitionStyle);
        Assert.Equal(FileSystemType.Ntfs, cmd.FileSystem);
        Assert.Equal("64kb", cmd.ClusterSize.Key);
        Assert.Equal(1024, cmd.ReservedSpaceMb);
        Assert.False(cmd.Align4Kb);
        Assert.False(cmd.SecureBoot);
        Assert.Equal("CroketVentoy", cmd.VolumeLabel);
        Assert.True(cmd.AutoConfirm);
        Assert.True(cmd.DryRun);
        Assert.True(cmd.JsonOutput);
        Assert.Equal("en-GB", cmd.LanguageOverride);
    }

    [Fact]
    public void Parse_Phase2MenuOrderAndAlias_NormalizesPathsAndSettings()
    {
        var orderCmd = CommandLineParser.Parse([
            "menu", "order",
            "--drive", "/dev/sdb",
            "--images", @"Windows11.iso,ISO\ubuntu.iso",
            "--default", "Windows11.iso",
            "--timeout", "15",
            "--mode", "tree"
        ]);

        Assert.Equal(CliCommandKind.MenuOrder, orderCmd.Kind);
        Assert.Equal(["/Windows11.iso", "/ISO/ubuntu.iso"], orderCmd.OrderedImages);
        Assert.Equal("Windows11.iso", orderCmd.DefaultImage);
        Assert.Equal(15, orderCmd.MenuTimeoutSeconds);
        Assert.Equal(VentoyMenuMode.TreeView, orderCmd.MenuMode);
    }

    [Fact]
    public void Parse_Phase4UnattendedCreate_MapsWindowsAndLinuxOptions()
    {
        var cmd = CommandLineParser.Parse([
            "unattended", "create",
            "--drive", "E:",
            "--image", "/Win11.iso",
            "--os", "win11",
            "--hostname", "KORA-PC",
            "--user", "admin",
            "--password", "Secret!",
            "--locale", "es-ES",
            "--keyboard", "es",
            "--no-bypass-win11",
            "--no-ssh",
            "--timeout", "12"
        ]);

        Assert.Equal(CliCommandKind.UnattendedCreate, cmd.Kind);
        Assert.Equal(UnattendedOsFamily.Windows11, cmd.UnattendedOsFamily);
        Assert.Equal("KORA-PC", cmd.ComputerName);
        Assert.Equal("admin", cmd.Username);
        Assert.False(cmd.BypassWin11Requirements);
        Assert.False(cmd.EnableSsh);
        Assert.Equal(12, cmd.MenuTimeoutSeconds);
    }

    [Fact]
    public void Parse_Phase5To8Commands_CatalogLangAndRepair()
    {
        var catCmd = CommandLineParser.Parse([
            "catalog", "download",
            "--drive", "E:",
            "--ids", "ubuntu-24.04-desktop,debian-12-netinst",
            "--position", "top",
            "--no-sha256",
            "--dry-run"
        ]);
        Assert.Equal(CliCommandKind.CatalogDownload, catCmd.Kind);
        Assert.Equal(["ubuntu-24.04-desktop", "debian-12-netinst"], catCmd.CatalogIds);
        Assert.Equal(IsoInsertPosition.Top, catCmd.CatalogInsertPosition);
        Assert.False(catCmd.VerifySha256);
        Assert.True(catCmd.DryRun);

        var langCmd = CommandLineParser.Parse([
            "lang", "export",
            "--code", "es-ES",
            "--output", "./es-ES.crkwtranslation"
        ]);
        Assert.Equal(CliCommandKind.LangExport, langCmd.Kind);
        Assert.Equal("es-ES", langCmd.TranslationCode);
        Assert.Equal("./es-ES.crkwtranslation", langCmd.OutputFilePath);

        var repairCmd = CommandLineParser.Parse([
            "repair", "install",
            "--drive", "E:",
            "--include-support",
            "--dry-run"
        ]);
        Assert.Equal(CliCommandKind.RepairInstall, repairCmd.Kind);
        Assert.True(repairCmd.IncludeSupportIso);
        Assert.True(repairCmd.DryRun);
    }

    [Theory]
    [InlineData("unknown-cmd")]
    [InlineData("images")]
    [InlineData("install --partition invalid")]
    [InlineData("install --fs invalidfs")]
    [InlineData("install --cluster 99kb")]
    [InlineData("install --reserve nope")]
    [InlineData("menu order --timeout -5")]
    [InlineData("unattended create --os dos")]
    public void Parse_InvalidArguments_ReturnsErrorCommand(string rawArgs)
    {
        ArgumentNullException.ThrowIfNull(rawArgs);
        var cmd = CommandLineParser.Parse(rawArgs.Split(' ', StringSplitOptions.RemoveEmptyEntries));

        Assert.Equal(CliCommandKind.Error, cmd.Kind);
        Assert.False(string.IsNullOrWhiteSpace(cmd.ErrorMessage));
    }

    [Fact]
    public async Task CommandExecutor_ExecutesListInstallAndUpdateAllWithFakeDependencies()
    {
        var drives = new List<UsbDriveInfo>
        {
            new()
            {
                DevicePath = @"\\.\PhysicalDrive1",
                PhysicalDriveNumber = 1,
                DriveLetterOrMount = "E:",
                Name = "SanDisk Ventoy 1",
                SizeBytes = 64L * 1024 * 1024 * 1024,
                IsVentoyInstalled = true,
                InstalledVentoyVersion = "1.0.99"
            },
            new()
            {
                DevicePath = @"\\.\PhysicalDrive2",
                PhysicalDriveNumber = 2,
                DriveLetterOrMount = "F:",
                Name = "Kingston Ventoy 2",
                SizeBytes = 32L * 1024 * 1024 * 1024,
                IsVentoyInstalled = true,
                InstalledVentoyVersion = "1.0.97"
            },
            new()
            {
                DevicePath = @"\\.\PhysicalDrive3",
                PhysicalDriveNumber = 3,
                DriveLetterOrMount = "G:",
                Name = "Clean USB",
                HardwareId = "U|0000000005\u0006\u0018",
                SizeBytes = 16L * 1024 * 1024 * 1024,
                IsVentoyInstalled = false
            },
            new() { DevicePath = @"\\.\PhysicalDrive4", PhysicalDriveNumber = 4, DriveLetterOrMount = "H:", Name = "No serial", HardwareId = "U|", SizeBytes = 64000 },
            new() { DevicePath = @"\\.\PhysicalDrive5", PhysicalDriveNumber = 5, DriveLetterOrMount = "I:", Name = "Nothing", HardwareId = "|", SizeBytes = 64000, IsUsb = true },
            new() { DevicePath = "/dev/sdj", DriveLetterOrMount = "/dev/sdj", Name = "No unique", HardwareId = "|S1", SizeBytes = 64000, IsUsb = true }
        };

        var fakeBackend = new FakeVentoyBackend();
        var loc = new LocalizationService(AppLanguage.English);
        var orchestrator = new VentoyOrchestrator(
            localization: loc,
            driveDetector: new FakeDriveDetector(drives),
            backend: fakeBackend);
        var executor = new CommandExecutor(orchestrator, new ConsoleRenderer(loc));

        // 1. Version
        Assert.Equal(0, await executor.ExecuteAsync(CommandLineParser.Parse(["--version"])));

        // 2. Install on clean drive G: with --yes
        var installCode = await executor.ExecuteAsync(CommandLineParser.Parse([
            "install", "--drive", "G:", "--partition", "gpt", "--fs", "exfat", "--yes", "--json"
        ]));
        Assert.Equal(0, installCode);
        var recordedInstall = Assert.Single(fakeBackend.Installs);
        Assert.Equal("G:", recordedInstall.TargetDrive.DriveLetterOrMount);
        Assert.Equal(PartitionStyle.Gpt, recordedInstall.PartitionStyle);

        // 3. Update --all updates only the 2 installed drives
        var updateAllCode = await executor.ExecuteAsync(CommandLineParser.Parse([
            "update", "--all", "--yes", "--json"
        ]));
        Assert.Equal(0, updateAllCode);
        Assert.Equal(2, fakeBackend.Updates.Count);
        Assert.Contains(fakeBackend.Updates, d => d.DriveLetterOrMount == "E:");
        Assert.Contains(fakeBackend.Updates, d => d.DriveLetterOrMount == "F:");

        // 4. Unknown drive returns exit code 2
        var missingCode = await executor.ExecuteAsync(CommandLineParser.Parse([
            "install", "--drive", "Z:", "--yes", "--json"
        ]));
        Assert.Equal(2, missingCode);

        // 5. A drive that is no longer the chosen one is not written
        Assert.Equal(2, await executor.ExecuteAsync(CommandLineParser.Parse(["install", "--drive", "G:", "--hardware-id", "other", "--yes", "--json"])));
        Assert.Equal(2, await executor.ExecuteAsync(CommandLineParser.Parse(["install", "--drive", "G:", "--hardware-id", "U|0000000006", "--yes", "--json"])));
        Assert.Equal(2, await executor.ExecuteAsync(CommandLineParser.Parse(["install", "--drive", "G:", "--hardware-id", "V|0000000005", "--yes", "--json"])));
        Assert.Single(fakeBackend.Installs);
        Assert.Equal(0, await executor.ExecuteAsync(CommandLineParser.Parse(["install", "--drive", "G:", "--hardware-id", "U|0000000005", "--yes", "--json"])));
        Assert.Equal(2, fakeBackend.Installs.Count);

        // 6. Without a serial number, the model and the size are needed. Without a unique identifier, it is refused
        string[] noSerial = ["install", "--yes", "--json", "--drive", "H:", "--hardware-id", "U|"];
        Assert.Equal(2, await executor.ExecuteAsync(CommandLineParser.Parse(noSerial)));
        Assert.Equal(2, await executor.ExecuteAsync(CommandLineParser.Parse([.. noSerial, "--hardware-model", "No serial", "--hardware-size", "64001"])));
        Assert.Equal(2, await executor.ExecuteAsync(CommandLineParser.Parse(["install", "--yes", "--json", "--drive", "I:", "--hardware-id", "|", "--hardware-model", "Nothing", "--hardware-size", "64000"])));
        Assert.Equal(2, fakeBackend.Installs.Count);
        Assert.Equal(0, await executor.ExecuteAsync(CommandLineParser.Parse([.. noSerial, "--hardware-model", "No serial", "--hardware-size", "64000"])));
        Assert.Equal(3, fakeBackend.Installs.Count);

        // 7. Update --all fails if one of them fails, also with JSON, and goes on with the rest
        fakeBackend.FailingDrive = "E:";
        Assert.Equal(1, await executor.ExecuteAsync(CommandLineParser.Parse(["update", "--all", "--json"])));
        Assert.Equal(4, fakeBackend.Updates.Count);

        // 8. "--yes" does not accept the risk of a protection that cannot be read. Its own option does, once
        fakeBackend.FailingDrive = null;
        fakeBackend.NeedsAnswer = true;
        foreach (var command in new string[][] { ["install", "--drive", "G:", "--yes"], ["install", "--drive", "G:", "--yes", "--json"], ["update", "--drive", "E:", "--yes"] })
        {
            Assert.Equal(ProtectionQuestion.ExitCode, await executor.ExecuteAsync(CommandLineParser.Parse(command)));
            Assert.Equal((3, 4), (fakeBackend.Installs.Count, fakeBackend.Updates.Count));
        }

        Assert.Equal(0, await executor.ExecuteAsync(CommandLineParser.Parse(["install", "--drive", "G:", "--yes", "--accept-protection-risk"])));
        Assert.Equal(0, await executor.ExecuteAsync(CommandLineParser.Parse(["update", "--all", "--json", "--accept-protection-risk"])));
        Assert.Equal((4, 6), (fakeBackend.Installs.Count, fakeBackend.Updates.Count));
        Assert.False(fakeBackend.IsProtectionRiskAccepted);

        // 9. Without a unique identifier, the serial number, the model and the size are needed
        fakeBackend.NeedsAnswer = false;
        string[] noUnique = ["install", "--yes", "--json", "--drive", "/dev/sdj", "--hardware-id"];
        string[] details = ["--hardware-model", "No unique", "--hardware-size", "64000"];
        foreach (var refused in new string[][] { ["|S1"], ["|S2", .. details], ["U|S1", .. details], ["|", .. details] })
        {
            Assert.Equal(2, await executor.ExecuteAsync(CommandLineParser.Parse([.. noUnique, .. refused])));
        }

        Assert.Equal(4, fakeBackend.Installs.Count);
        Assert.Equal(0, await executor.ExecuteAsync(CommandLineParser.Parse([.. noUnique, "|S1", .. details])));
        Assert.Equal(5, fakeBackend.Installs.Count);
    }

    private sealed class FakeDriveDetector(IReadOnlyList<UsbDriveInfo> drives) : IDriveDetector
    {
        public Task<IReadOnlyList<UsbDriveInfo>> GetConnectedUsbDrivesAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(drives);

        public IReadOnlyList<FileSystemType> GetAvailableFileSystems() =>
            [FileSystemType.ExFat, FileSystemType.Ntfs, FileSystemType.Fat32, FileSystemType.Udf];
    }

    private sealed class FakeVentoyBackend : IVentoyBackend
    {
        public List<InstallOptions> Installs { get; } = [];
        public List<UsbDriveInfo> Updates { get; } = [];
        public string? FailingDrive { get; set; }

        public bool IsWriting => false;

        public bool IsProtectionRiskAccepted { get; set; }

        public bool NeedsAnswer { get; set; }

        public Task<OperationResult> InstallAsync(
            InstallOptions options,
            IProgress<OperationProgress>? progress = null,
            CancellationToken cancellationToken = default)
        {
            if (NeedsAnswer && !IsProtectionRiskAccepted)
            {
                return Task.FromResult(OperationResult.Fail("unknown", ProtectionQuestion.ExitCode));
            }

            Installs.Add(options);
            progress?.Report(new OperationProgress(100, "Completed", isCompleted: true));
            return Task.FromResult(OperationResult.Ok($"Installed on {options.TargetDrive.DriveLetterOrMount}"));
        }

        public Task<OperationResult> UpdateAsync(
            UsbDriveInfo drive,
            bool dryRun = false,
            IProgress<OperationProgress>? progress = null,
            CancellationToken cancellationToken = default)
        {
            if (NeedsAnswer && !IsProtectionRiskAccepted)
            {
                return Task.FromResult(OperationResult.Fail("unknown", ProtectionQuestion.ExitCode));
            }

            Updates.Add(drive);
            progress?.Report(new OperationProgress(100, "Completed", isCompleted: true));
            if (drive.DriveLetterOrMount == FailingDrive)
            {
                return Task.FromResult(OperationResult.Fail("broken"));
            }

            return Task.FromResult(OperationResult.Ok($"Updated {drive.DriveLetterOrMount}"));
        }
    }
}
