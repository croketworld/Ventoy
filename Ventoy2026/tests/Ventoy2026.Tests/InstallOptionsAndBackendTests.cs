using Ventoy2026.Core.Models;
using Ventoy2026.Core.Services;
using Xunit;

namespace Ventoy2026.Tests;

public sealed class InstallOptionsAndBackendTests
{
    [Fact]
    public void ClusterSizeOption_All_ContainsDefaultPlus15Sizes()
    {
        Assert.Equal(16, ClusterSizeOption.All.Count);
        Assert.True(ClusterSizeOption.All[0].IsDefault);
        Assert.Null(ClusterSizeOption.All[0].SizeInBytes);
        Assert.Equal("2kb", ClusterSizeOption.All[1].Key);
        Assert.Equal(2 * 1024, ClusterSizeOption.All[1].SizeInBytes);
        Assert.Equal("32mb", ClusterSizeOption.All[^1].Key);
        Assert.Equal(32 * 1024 * 1024, ClusterSizeOption.All[^1].SizeInBytes);
    }

    [Theory]
    [InlineData(null, "default", null)]
    [InlineData("", "default", null)]
    [InlineData("default", "default", null)]
    [InlineData("DEFAULT", "default", null)]
    [InlineData("4kb", "4kb", 4096)]
    [InlineData(" 64 KB ", "64kb", 65536)]
    [InlineData("1mb", "1mb", 1048576)]
    [InlineData("32MB", "32mb", 33554432)]
    public void ClusterSizeOption_TryParse_ValidValues(string? input, string expectedKey, int? expectedBytes)
    {
        var ok = ClusterSizeOption.TryParse(input, out var option);

        Assert.True(ok);
        Assert.Equal(expectedKey, option.Key);
        Assert.Equal(expectedBytes, option.SizeInBytes);
    }

    [Theory]
    [InlineData("3kb")]
    [InlineData("64mb")]
    [InlineData("invalid")]
    public void ClusterSizeOption_TryParse_InvalidValuesReturnFalse(string input)
    {
        var ok = ClusterSizeOption.TryParse(input, out var option);

        Assert.False(ok);
        Assert.Equal(ClusterSizeOption.Default, option);
    }

    [Theory]
    [InlineData("1gb", 1024)]
    [InlineData("512mb", 512)]
    [InlineData("2.5 GB", 2560)]
    [InlineData("1,5gb", 1536)]
    [InlineData("256m", 256)]
    [InlineData("4g", 4096)]
    public void SpaceSizeParser_TryParseToMegabytes_ValidInputs(string input, long expectedMb)
    {
        var ok = SpaceSizeParser.TryParseToMegabytes(input, out var mb);

        Assert.True(ok);
        Assert.Equal(expectedMb, mb);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("0mb")]
    [InlineData("-512mb")]
    [InlineData("100tb")]
    [InlineData("500")]
    [InlineData("abc")]
    public void SpaceSizeParser_TryParseToMegabytes_InvalidInputsReturnFalse(string? input)
    {
        var ok = SpaceSizeParser.TryParseToMegabytes(input, out var mb);

        Assert.False(ok);
        Assert.Equal(0, mb);
    }

    [Theory]
    [InlineData(0, "0 MB")]
    [InlineData(512, "512 MB")]
    [InlineData(1024, "1 GB")]
    [InlineData(2048, "2 GB")]
    [InlineData(1536, "1.5 GB (1536 MB)")]
    public void SpaceSizeParser_FormatMegabytes_FormatsHumanReadable(long mb, string expected)
    {
        Assert.Equal(expected, SpaceSizeParser.FormatMegabytes(mb));
    }

    [Fact]
    public void UsbDriveInfo_GetDisplayLabel_IncludesInstalledTagAndVersion()
    {
        var installed = new UsbDriveInfo
        {
            DevicePath = @"\\.\PhysicalDrive2",
            PhysicalDriveNumber = 2,
            DriveLetterOrMount = "E:",
            Name = "SanDisk Extreme PRO",
            VolumeLabel = "Ventoy",
            SizeBytes = 64L * 1024 * 1024 * 1024,
            IsVentoyInstalled = true,
            InstalledVentoyVersion = "1.0.99"
        };

        var label = installed.GetDisplayLabel("instalado");

        Assert.Contains("E:", label, StringComparison.Ordinal);
        Assert.Contains("SanDisk Extreme PRO [Ventoy]", label, StringComparison.Ordinal);
        Assert.Contains("64 GB", label, StringComparison.Ordinal);
        Assert.Contains("(instalado v1.0.99)", label, StringComparison.Ordinal);
    }

    [Fact]
    public void UsbDriveInfo_GetDisplayLabel_CleanDriveOmitsInstalledTag()
    {
        var clean = new UsbDriveInfo
        {
            DevicePath = "/dev/sdb",
            DriveLetterOrMount = "/dev/sdb",
            Name = "Kingston DataTraveler",
            SizeBytes = 32L * 1024 * 1024 * 1024,
            IsVentoyInstalled = false
        };

        var label = clean.GetDisplayLabel("installed");

        Assert.DoesNotContain("installed", label, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("/dev/sdb - Kingston DataTraveler (32 GB)", label, StringComparison.Ordinal);
    }

    [Fact]
    public void ExistingVentoyBackend_BuildWindowsInstallArgs_MapsAllOptions()
    {
        Assert.True(ClusterSizeOption.TryParse("64kb", out var cluster64));
        var drive = new UsbDriveInfo
        {
            DevicePath = @"\\.\PhysicalDrive3",
            PhysicalDriveNumber = 3,
            DriveLetterOrMount = "F:",
            Name = "Samsung BAR Plus"
        };

        var options = new InstallOptions
        {
            TargetDrive = drive,
            PartitionStyle = PartitionStyle.Gpt,
            FileSystem = FileSystemType.Ntfs,
            ClusterSize = cluster64,
            ReservedSpaceMb = 2048,
            AlignPartition4Kb = false,
            SecureBootSupport = false
        };

        var args = ExistingVentoyBackend.BuildWindowsInstallArgs(options);

        Assert.Equal("VTOYCLI /I /PhyDrive:3 /GPT /R:2048 /No4K /NoSB /FS:NTFS /ClusterSize:65536", args);
    }

    [Fact]
    public void ExistingVentoyBackend_BuildLinuxInstallArgs_MapsAllOptions()
    {
        var drive = new UsbDriveInfo
        {
            DevicePath = "/dev/sdc",
            DriveLetterOrMount = "/dev/sdc",
            Name = "Corsair Voyager"
        };

        var options = new InstallOptions
        {
            TargetDrive = drive,
            PartitionStyle = PartitionStyle.Gpt,
            FileSystem = FileSystemType.Ext4,
            ReservedSpaceMb = 1024,
            SecureBootSupport = true,
            VolumeLabel = "CroketUSB"
        };

        var args = ExistingVentoyBackend.BuildLinuxInstallArgs(options);

        Assert.Equal("-I -g -r 1024 -s -L \"CroketUSB\" \"/dev/sdc\"", args);
    }
}
