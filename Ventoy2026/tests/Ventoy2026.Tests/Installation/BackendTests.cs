using System.Runtime.InteropServices;
using Ventoy2026.Cli.Cli;
using Ventoy2026.Core.Localization;
using Ventoy2026.Core.Models;
using Ventoy2026.Core.Services;
using Ventoy2026.Core.Services.Installation;
using Xunit;

namespace Ventoy2026.Tests.Installation;

public sealed class BackendTests : IDisposable
{
    private const string Finished = "Create partitions\nFormat partition 1\nwriting data to disk ...\nsync data ...\nInstall Ventoy to /dev/sdx successfully finished.\n";
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"ventoy2026-backend-{Guid.NewGuid():N}");
    private readonly LocalizationService _loc = new(AppLanguage.English);

    private readonly UsbDriveInfo _drive = new()
    {
        DevicePath = "/dev/sdx",
        PhysicalDriveNumber = 7,
        HardwareId = "usb-1",
        DriveLetterOrMount = "X:",
        Name = "Not real",
        SizeBytes = 1L << 34,
        IsVentoyInstalled = true
    };

    public BackendTests()
    {
        foreach (var file in new[] { "boot/boot.img", "boot/core.img.xz", "ventoy/ventoy.disk.img.xz", "ventoy/version", "Ventoy2Disk.sh", "altexe/Ventoy2Disk_X64.exe", "altexe/Ventoy2Disk_ARM64.exe" })
        {
            var path = Path.Combine(_folder, file);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, string.Empty);
        }
    }

    [Fact]
    public async Task WindowsUsesTheRealProgressAndResult()
    {
        await File.WriteAllTextAsync(Path.Combine(_folder, "cli_done.txt"), "0\n");
        await File.WriteAllTextAsync(Path.Combine(_folder, "cli_log.txt"), "[ERROR] of another day\n");
        var runner = new FakeRunner(_ =>
        {
            Assert.False(File.Exists(Path.Combine(_folder, "cli_done.txt")));
            File.WriteAllText(Path.Combine(_folder, "cli_done.txt"), "0\n");
            return new ProcessOutcome(0, string.Empty, string.Empty);
        });
        var progress = new ListProgress();
        var result = await Backend(runner, isWindows: true).InstallAsync(Options() with { PartitionStyle = PartitionStyle.Gpt, ReservedSpaceMb = 2048, SecureBootSupport = false, FileSystem = FileSystemType.Ntfs }, progress);

        Assert.True(result.Success, result.Message);
        var request = Assert.Single(runner.Requests);
        Assert.Equal(["VTOYCLI", "/I", "/PhyDrive:7", "/GPT", "/R:2048", "/NoSB", "/FS:NTFS"], request.Arguments);
        Assert.Equal(_folder, request.WorkingDirectory);
        Assert.True(progress.Reports[^1].IsCompleted);
    }

    [Fact]
    public async Task WindowsFailuresAreToldWithTheirReason()
    {
        // The installer ends with 0, but did not write its result.
        var silent = await Backend(new FakeRunner(_ => new ProcessOutcome(0, string.Empty, string.Empty)), isWindows: true).InstallAsync(Options());
        Assert.False(silent.Success);

        var withReason = await Backend(
            new FakeRunner(_ =>
            {
                File.WriteAllText(Path.Combine(_folder, "cli_done.txt"), "1\n");
                File.AppendAllText(Path.Combine(_folder, "cli_log.txt"), "[ERROR] PhyDrive 7 is NOT USB type\n[ERROR] ######### Ventoy CLI FAILED #########\n");
                return new ProcessOutcome(1, string.Empty, string.Empty);
            }),
            isWindows: true).InstallAsync(Options());
        Assert.Equal("PhyDrive 7 is NOT USB type", withReason.Message);

        var progress = new ListProgress();
        var noPermission = await Backend(new FakeRunner(_ => new ProcessOutcome(-1, string.Empty, "x", 740)), isWindows: true).UpdateAsync(_drive, progress: progress);
        Assert.Equal(_loc.T("install.needs_admin"), noPermission.Message);
        Assert.True(progress.Reports[^1].IsError);
    }

    [Fact]
    public async Task LinuxInstallsAndThenGivesTheChosenFormat()
    {
        var runner = new FakeRunner(request => new ProcessOutcome(0, request.FileName == "/bin/sh" ? Finished : string.Empty, string.Empty));
        Assert.True(ClusterSizeOption.TryParse("64kb", out var cluster));
        var progress = new ListProgress();
        var result = await Backend(runner, isWindows: false).InstallAsync(Options() with { FileSystem = FileSystemType.Ntfs, ClusterSize = cluster, VolumeLabel = "CROKET" }, progress);

        Assert.True(result.Success, result.Message);
        Assert.Equal(2, runner.Requests.Count);
        Assert.Equal([Path.Combine(_folder, "Ventoy2Disk.sh"), "-I", "-s", "-L", "CROKET", "/dev/sdx"], runner.Requests[0].Arguments);
        Assert.Equal("y\ny\n", runner.Requests[0].Input);
        Assert.Equal("mkfs.ntfs", runner.Requests[1].FileName);
        Assert.Equal(["-Q", "-L", "CROKET", "-c", "65536", "/dev/sdx1"], runner.Requests[1].Arguments);
        Assert.Equal([1, 20, 40, 60, 80, 92, 100], progress.Reports.Select(report => report.Percentage));
    }

    [Theory]
    [InlineData(1, "\u001b[31mFailed to access /dev/sdx\u001b[0m\n\n", "", "Failed to access /dev/sdx")]
    [InlineData(0, "NOT exist\n", "", "NOT exist")]
    [InlineData(3, "", "", "the Ventoy installer ended with code 3")]
    [InlineData(1, "x\n", "real reason\n", "real reason")]
    public async Task LinuxFailuresAreToldAndNothingIsFormatted(int code, string output, string error, string expected)
    {
        var runner = new FakeRunner(_ => new ProcessOutcome(code, output, error));
        var result = await Backend(runner, isWindows: false).InstallAsync(Options() with { FileSystem = FileSystemType.Ext4 });
        Assert.Equal((false, expected), (result.Success, result.Message));
        Assert.Single(runner.Requests);
    }

    [Fact]
    public async Task NothingIsWrittenIfTheDriveIsAnother()
    {
        var runner = new FakeRunner(_ => throw new InvalidOperationException());
        foreach (var isWindows in new[] { true, false })
        {
            var detector = new FakeDetector();
            var backend = Backend(runner, isWindows, detector);
            foreach (var drives in new UsbDriveInfo[][] { [], [_drive with { HardwareId = "usb-2" }], [_drive with { SizeBytes = 1 }], [_drive with { Name = "Other" }] })
            {
                detector.Drives = drives;
                Assert.Equal(_loc.T("drive.changed", "X:"), (await backend.InstallAsync(Options())).Message);
                Assert.Equal(_loc.T("drive.changed", "X:"), (await backend.UpdateAsync(_drive)).Message);
            }

            detector.Drives = [_drive with { IsVentoyInstalled = false }];
            Assert.False((await backend.UpdateAsync(_drive)).Success);
            detector.Failure = new DriveDetectionException("broken");
            await Assert.ThrowsAsync<DriveDetectionException>(() => backend.InstallAsync(Options()));
        }

        Assert.Empty(runner.Requests);
    }

    [Fact]
    public async Task NothingIsWrittenWithoutTheOfficialPackageOrTheTool()
    {
        var runner = new FakeRunner(_ => throw new InvalidOperationException());
        var noTool = await Backend(runner, isWindows: false, tools: false).InstallAsync(Options() with { FileSystem = FileSystemType.Btrfs });
        Assert.Contains("mkfs.btrfs", noTool.Message, StringComparison.Ordinal);

        File.Delete(Path.Combine(_folder, "boot", "core.img.xz"));
        Assert.Contains("core.img.xz", (await Backend(runner, isWindows: true).InstallAsync(Options())).Message, StringComparison.Ordinal);
        Assert.Contains("core.img.xz", (await Backend(runner, isWindows: false).UpdateAsync(_drive)).Message, StringComparison.Ordinal);
        Assert.Empty(runner.Requests);
    }

    [Fact]
    public async Task ACancellationOnlyCountsBeforeWriting()
    {
        using var source = new CancellationTokenSource();
        ExistingVentoyBackend? backend = null;
        backend = Backend(
            new FakeRunner(_ =>
            {
                Assert.True(backend!.IsWriting);
                source.Cancel();
                return new ProcessOutcome(0, Finished, string.Empty);
            }),
            isWindows: false);
        Assert.True((await backend.InstallAsync(Options(), cancellationToken: source.Token)).Success);
        Assert.False(backend.IsWriting);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => backend.InstallAsync(Options(), cancellationToken: source.Token));
    }

    [Fact]
    public async Task ADriveWithoutSerialNumber_IsCheckedAgainJustBeforeWriting()
    {
        var chosen = _drive with { HardwareId = "U|" };
        foreach (var found in new[] { chosen with { HardwareId = "U|S" }, chosen with { HardwareId = "V|" }, chosen with { Name = "Other" }, chosen with { SizeBytes = 1 } })
        {
            var runner = new FakeRunner(_ => throw new InvalidOperationException());
            var result = await Backend(runner, isWindows: true, new FakeDetector(found)).InstallAsync(Options() with { TargetDrive = chosen });
            Assert.Equal(_loc.T("drive.changed", "X:"), result.Message);
            Assert.Empty(runner.Requests);
        }
    }

    [Fact]
    public async Task ADriveWithoutUniqueIdentifier_IsCheckedAgainJustBeforeWriting()
    {
        var chosen = _drive with { HardwareId = "|S1", IsUsb = true };
        foreach (var found in new[] { chosen with { HardwareId = "U|S1" }, chosen with { HardwareId = "|S2" }, chosen with { HardwareId = "|" }, chosen with { IsUsb = false }, chosen with { Name = "Other" }, chosen with { SizeBytes = 1 } })
        {
            var runner = new FakeRunner(_ => throw new InvalidOperationException());
            var backend = Backend(runner, isWindows: false, new FakeDetector(found));
            Assert.Equal(_loc.T("drive.changed", "X:"), (await backend.InstallAsync(Options() with { TargetDrive = chosen })).Message);
            Assert.Equal(_loc.T("drive.changed", "X:"), (await backend.UpdateAsync(chosen)).Message);
            Assert.Empty(runner.Requests);
        }

        var writes = new FakeRunner(_ => new ProcessOutcome(0, Finished, string.Empty));
        Assert.True((await Backend(writes, isWindows: false, new FakeDetector(chosen)).InstallAsync(Options() with { TargetDrive = chosen })).Success);
    }

    [Fact]
    public async Task APreviewShowsTheRealCommandAndRunsNothing()
    {
        var runner = new FakeRunner(_ => throw new InvalidOperationException());
        var update = await Backend(runner, isWindows: true).UpdateAsync(_drive, dryRun: true);
        Assert.EndsWith("VTOYCLI /U /PhyDrive:7", update.CommandExecuted, StringComparison.Ordinal);
        var install = await Backend(runner, isWindows: false).InstallAsync(Options() with { FileSystem = FileSystemType.Xfs, DryRun = true });
        Assert.EndsWith("/dev/sdx && mkfs.xfs -f -L Ventoy /dev/sdx1", install.CommandExecuted, StringComparison.Ordinal);
        Assert.Empty(runner.Requests);
    }

    [Theory]
    [InlineData(true, FileSystemType.Ext4, "default", true, "Ventoy", "install.unsupported.fs")]
    [InlineData(true, FileSystemType.ExFat, "64kb", true, "Ventoy", "install.unsupported.cluster")]
    [InlineData(true, FileSystemType.ExFat, "default", false, "Ventoy", "install.unsupported.align")]
    [InlineData(true, FileSystemType.ExFat, "default", true, "Mine", "install.unsupported.label")]
    [InlineData(false, FileSystemType.Fat32, "128kb", true, "Ventoy", "install.unsupported.cluster")]
    [InlineData(false, FileSystemType.Ext4, "4kb", true, "Ventoy", "install.unsupported.cluster")]
    [InlineData(false, FileSystemType.ExFat, "default", true, "x /dev/sda", "install.invalid.label")]
    [InlineData(false, FileSystemType.ExFat, "default", true, "-u", "install.invalid.label")]
    [InlineData(false, FileSystemType.ExFat, "32mb", true, "Mine", null)]
    [InlineData(true, FileSystemType.Udf, "default", true, "Ventoy", null)]
    public async Task WhatCannotBeAppliedIsRefused(bool isWindows, FileSystemType fileSystem, string cluster, bool align, string label, string? key)
    {
        Assert.True(ClusterSizeOption.TryParse(cluster, out var size));
        var options = Options() with { FileSystem = fileSystem, ClusterSize = size, AlignPartition4Kb = align, VolumeLabel = label, DryRun = true };
        var result = await Backend(new FakeRunner(_ => throw new InvalidOperationException()), isWindows).InstallAsync(options);
        Assert.Equal(key is null, result.Success);
        if (key is not null)
        {
            Assert.Equal(_loc.T(key), result.Message);
            Assert.NotEqual(key, result.Message);
        }
    }

    [Fact]
    public void ThePackageIsNeverTakenFromTheCurrentFolder()
    {
        Assert.Equal(Path.Combine(_folder, "INSTALL"), VentoyPackage.Find(" ", _folder).Folder);
        var package = VentoyPackage.Find(_folder, "other");
        Assert.Equal(_folder, package.Folder);
        Assert.Null(package.MissingFile);
        Assert.EndsWith(Path.Combine("altexe", "Ventoy2Disk_ARM64.exe"), package.FindWindowsInstaller(Architecture.Arm64), StringComparison.Ordinal);
        Assert.Null(package.FindWindowsInstaller(Architecture.X86));
    }

    [Fact]
    public async Task OurBootMenu_IsNeverTakenFromTheOfficialPackage()
    {
        var package = VentoyPackage.Find(null, _folder, BootMenu.CroketWorld);
        Assert.Equal(Path.Combine(_folder, "INSTALL-CroketWorld"), package.Folder);

        var runner = new FakeRunner(_ => throw new InvalidOperationException());
        package = VentoyPackage.Find(_folder, "other", BootMenu.CroketWorld);
        var result = await new ExistingVentoyBackend(_loc, new FakeDetector(_drive), runner, package, isWindows: true, _ => true).InstallAsync(Options());
        Assert.False(result.Success);
        Assert.Equal(_loc.T("install.croket_menu_incomplete", _folder, Path.Combine("ventoy", "croketworld")), result.Message);
        Assert.Empty(runner.Requests);

        await File.WriteAllTextAsync(Path.Combine(_folder, "ventoy", "croketworld"), "1.1.19");
        Assert.Null(package.MissingFile);
    }

    [Theory]
    [InlineData(new string[0], BootMenu.Official)]
    [InlineData(new[] { "--boot-menu", "official" }, BootMenu.Official)]
    [InlineData(new[] { "--boot-menu", "CroketWorld" }, BootMenu.CroketWorld)]
    public void TheOfficialBootMenuIsTheDefault(string[] options, BootMenu expected)
    {
        Assert.Equal(expected, CommandLineParser.Parse(["install", "--drive", "E:", .. options]).BootMenu);
        Assert.Equal(CliCommandKind.Error, CommandLineParser.Parse(["install", "--drive", "E:", "--boot-menu", "mine"]).Kind);
    }

    [Theory]
    [InlineData("/dev/sdb", "/dev/sdb1")]
    [InlineData("/dev/nvme0n1", "/dev/nvme0n1p1")]
    [InlineData("/dev/mmcblk0", "/dev/mmcblk0p1")]
    public void TheFirstPartitionHasItsRealName(string disk, string partition) => Assert.Equal(partition, InstallerLimits.GetFirstPartition(disk));

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private InstallOptions Options() => new() { TargetDrive = _drive };

    private ExistingVentoyBackend Backend(FakeRunner runner, bool isWindows, FakeDetector? detector = null, bool tools = true) =>
        new(_loc, detector ?? new FakeDetector(_drive), runner, new VentoyPackage(_folder), isWindows, _ => tools, new FakeProtection(new WriteProtection(WriteProtectionState.None)));
}
