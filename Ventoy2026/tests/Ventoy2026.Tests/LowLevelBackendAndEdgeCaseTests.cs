using System.Text.Json;
using Ventoy2026.Cli.Cli;
using Ventoy2026.Core.Localization;
using Ventoy2026.Core.Models;
using Ventoy2026.Core.Services;
using Xunit;

namespace Ventoy2026.Tests;

public sealed class LowLevelBackendAndEdgeCaseTests : IDisposable
{
    private readonly string _tempRoot;

    public LowLevelBackendAndEdgeCaseTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), $"ventoy2026-lowlevel-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempRoot);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempRoot))
        {
            Directory.Delete(_tempRoot, recursive: true);
        }
    }

    [Fact]
    public async Task ExistingVentoyBackend_InstallAsync_DryRunReportsCompletionAndSucceeds()
    {
        var loc = new LocalizationService(AppLanguage.English);
        var backend = new ExistingVentoyBackend(loc);
        var drive = new UsbDriveInfo
        {
            DevicePath = @"\\.\PhysicalDrive9",
            PhysicalDriveNumber = 9,
            DriveLetterOrMount = "X:",
            Name = "QEMU Test Virtual USB",
            SizeBytes = 16L * 1024 * 1024 * 1024
        };

        var options = new InstallOptions
        {
            TargetDrive = drive,
            PartitionStyle = PartitionStyle.Gpt,
            FileSystem = FileSystemType.ExFat,
            ReservedSpaceMb = 512,
            DryRun = true
        };

        var snapshots = new List<OperationProgress>();
        var progress = new SyncProgress<OperationProgress>(snapshots.Add);

        var result = await backend.InstallAsync(options, progress);

        Assert.True(result.Success, result.Message);
        Assert.Contains("DRY-RUN", result.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(snapshots, s => s.Percentage == 100 && s.IsCompleted);
    }

    [Fact]
    public async Task ExistingVentoyBackend_UpdateAsync_DryRunReportsCompletionAndSucceeds()
    {
        var loc = new LocalizationService(AppLanguage.Spanish);
        var backend = new ExistingVentoyBackend(loc);
        var drive = new UsbDriveInfo
        {
            DevicePath = @"\\.\PhysicalDrive9",
            PhysicalDriveNumber = 9,
            DriveLetterOrMount = "X:",
            Name = "QEMU Ventoy USB",
            IsVentoyInstalled = true,
            InstalledVentoyVersion = "1.0.99"
        };

        var snapshots = new List<OperationProgress>();
        var progress = new SyncProgress<OperationProgress>(snapshots.Add);

        var result = await backend.UpdateAsync(drive, dryRun: true, progress: progress);

        Assert.True(result.Success, result.Message);
        Assert.Contains("DRY-RUN", result.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(snapshots, s => s.Percentage == 100 && s.IsCompleted);
    }

    [Fact]
    public void ExistingVentoyBackend_BuildWindowsInstallArgs_MbrDefaultsOmitOptionalFlags()
    {
        var drive = new UsbDriveInfo
        {
            DevicePath = @"\\.\PhysicalDrive2",
            PhysicalDriveNumber = 2,
            DriveLetterOrMount = "E:",
            Name = "Test USB"
        };

        var options = new InstallOptions
        {
            TargetDrive = drive,
            PartitionStyle = PartitionStyle.Mbr,
            FileSystem = FileSystemType.ExFat,
            ClusterSize = ClusterSizeOption.Default,
            ReservedSpaceMb = 0,
            AlignPartition4Kb = true,
            SecureBootSupport = true
        };

        var args = ExistingVentoyBackend.BuildWindowsInstallArgs(options);

        Assert.Equal("VTOYCLI /I /PhyDrive:2 /FS:EXFAT", args);
    }

    [Fact]
    public void ExistingVentoyBackend_BuildLinuxInstallArgs_MapsGptSecureBootAndLabel()
    {
        var drive = new UsbDriveInfo
        {
            DevicePath = "/dev/sdc",
            DriveLetterOrMount = "/dev/sdc",
            Name = "Linux Virtual Disk"
        };

        var options = new InstallOptions
        {
            TargetDrive = drive,
            PartitionStyle = PartitionStyle.Gpt,
            FileSystem = FileSystemType.ExFat,
            ReservedSpaceMb = 1024,
            AlignPartition4Kb = true,
            SecureBootSupport = true,
            VolumeLabel = "CRKW_VENTOY"
        };

        var args = ExistingVentoyBackend.BuildLinuxInstallArgs(options);

        Assert.Contains("-I", args, StringComparison.Ordinal);
        Assert.Contains("-g", args, StringComparison.Ordinal);
        Assert.Contains("-s", args, StringComparison.Ordinal);
        Assert.Contains("-r 1024", args, StringComparison.Ordinal);
        Assert.Contains("/dev/sdc", args, StringComparison.Ordinal);
    }

    [Fact]
    public async Task VentoyImageManager_PreservesUnknownVentoyJsonSections_OnMenuSave()
    {
        var usbMount = Path.Combine(_tempRoot, "usb-preserve");
        var ventoyDir = Path.Combine(usbMount, "ventoy");
        Directory.CreateDirectory(ventoyDir);

        var initialJson = """
        {
          "theme": {
            "file": "/ventoy/theme/croket/theme.txt",
            "gfxmode": "1920x1080"
          },
          "auto_install": [
            {
              "image": "/ISO/ubuntu.iso",
              "template": ["/ventoy/unattended/ubuntu.yaml"]
            }
          ]
        }
        """;
        var jsonPath = Path.Combine(ventoyDir, "ventoy.json");
        await File.WriteAllTextAsync(jsonPath, initialJson);

        var drive = new UsbDriveInfo
        {
            DevicePath = @"\\.\PhysicalDrive4",
            DriveLetterOrMount = "H:",
            Name = "USB Preserve",
            DataPartitionMountPoint = usbMount,
            IsVentoyInstalled = true
        };

        var mgr = new VentoyImageManager(new LocalizationService(AppLanguage.English));
        var saveRes = await mgr.SaveBootMenuConfigAsync(drive, new VentoyBootMenuConfig
        {
            ImageOrder = ["/ISO/ubuntu.iso", "/ISO/win11.iso"],
            Aliases = new Dictionary<string, string> { ["/ISO/ubuntu.iso"] = "Ubuntu 26.04 LTS" },
            DefaultImage = "/ISO/ubuntu.iso",
            MenuTimeoutSeconds = 12,
            DefaultMenuMode = VentoyMenuMode.ListView
        });

        Assert.True(saveRes.Success, saveRes.Message);

        var updatedRaw = await File.ReadAllTextAsync(jsonPath);
        using var doc = JsonDocument.Parse(updatedRaw);
        Assert.True(doc.RootElement.TryGetProperty("theme", out var themeEl));
        Assert.Equal("1920x1080", themeEl.GetProperty("gfxmode").GetString());
        Assert.True(doc.RootElement.TryGetProperty("auto_install", out var autoEl));
        Assert.Equal(1, autoEl.GetArrayLength());
        Assert.True(doc.RootElement.TryGetProperty("image_list", out var imgListEl));
        Assert.Equal(2, imgListEl.GetArrayLength());
    }

    [Fact]
    public async Task VentoyImageManager_AddImageAsync_RejectsUnsupportedExtensionAndMissingFile()
    {
        var usbMount = Path.Combine(_tempRoot, "usb-reject");
        Directory.CreateDirectory(usbMount);
        var drive = new UsbDriveInfo
        {
            DevicePath = @"\\.\PhysicalDrive5",
            DriveLetterOrMount = "J:",
            Name = "USB Reject",
            DataPartitionMountPoint = usbMount,
            IsVentoyInstalled = true
        };

        var mgr = new VentoyImageManager(new LocalizationService(AppLanguage.English));

        var missingRes = await mgr.AddImageAsync(drive, Path.Combine(_tempRoot, "does-not-exist.iso"));
        Assert.False(missingRes.Success);

        var badExtFile = Path.Combine(_tempRoot, "readme.txt");
        await File.WriteAllTextAsync(badExtFile, "not a boot image");
        var badExtRes = await mgr.AddImageAsync(drive, badExtFile);
        Assert.False(badExtRes.Success);
    }

    [Fact]
    public void CommandLineParser_ParsesUppercaseAndMixedCaseFlagsEquivalently()
    {
        var cmd = CommandLineParser.Parse([
            "INSTALL", "--DRIVE", "E:", "--PARTITION", "GPT", "--FS", "NTFS",
            "--CLUSTER", "64KB", "--RESERVE", "2GB", "--ALIGN4K", "TRUE",
            "--DRY-RUN", "--YES", "--JSON"
        ]);

        Assert.Equal(CliCommandKind.Install, cmd.Kind);
        Assert.Equal("E:", cmd.DriveTarget);
        Assert.Equal(PartitionStyle.Gpt, cmd.PartitionStyle);
        Assert.Equal(FileSystemType.Ntfs, cmd.FileSystem);
        Assert.Equal(65536, cmd.ClusterSize.SizeInBytes);
        Assert.Equal(2048, cmd.ReservedSpaceMb);
        Assert.True(cmd.Align4Kb);
        Assert.True(cmd.DryRun);
        Assert.True(cmd.AutoConfirm);
        Assert.True(cmd.JsonOutput);
    }

    private sealed class SyncProgress<T>(Action<T> handler) : IProgress<T>
    {
        public void Report(T value) => handler(value);
    }
}
