using Ventoy2026.Core.Models;
using Ventoy2026.Core.Services;
using Ventoy2026.Core.Services.Installation;
using Xunit;

namespace Ventoy2026.Tests.Installation;

public sealed class DriveDetectorTests
{
    private const string Disks = """
        {"blockdevices":[
        {"path":"/dev/sda","tran":"usb","rm":false,"type":"disk","size":1000,"model":"System on USB","children":[{"type":"part","size":900,"children":[{"type":"lvm","mountpoint":"/"}]}]},
        {"path":"/dev/nvme0n1","tran":"nvme","rm":false,"type":"disk","size":1000},
        {"path":"/dev/sdb","tran":"usb","rm":true,"type":"disk","size":64000,"model":" Stick ","serial":"S1","wwn":null,"pttype":"dos","children":[{"size":60000,"label":"Ventoy","mountpoint":"/media/x"},{"size":33554432,"label":"VTOYEFI"}]},
        {"path":"/dev/sdc","tran":"usb","rm":true,"type":"disk","size":64000,"pttype":"gpt","children":[{"size":33554432,"label":null}]},
        {"path":"/dev/sdd","tran":"usb","rm":true,"type":"disk","size":64000,"children":[{"size":1,"label":"A"},{"size":33554432,"label":"DATA"}]},
        {"path":"/dev/sde","tran":"usb","rm":true,"type":"disk","size":0}]}
        """;

    [Fact]
    public async Task LinuxOffersOnlyUsbDrivesWithoutTheSystem()
    {
        var drives = await Linux(new ProcessOutcome(0, Disks, string.Empty)).GetConnectedUsbDrivesAsync();
        Assert.Equal(["/dev/sdb", "/dev/sdc", "/dev/sdd"], drives.Select(drive => drive.DevicePath));
        Assert.Equal([true, false, false], drives.Select(drive => drive.IsVentoyInstalled));
        Assert.Equal(("Stick", "Ventoy", "/media/x", "|S1", PartitionStyle.Mbr), (drives[0].Name, drives[0].VolumeLabel, drives[0].DataPartitionMountPoint, drives[0].HardwareId, drives[0].ExistingPartitionStyle));
        Assert.Equal([FileSystemType.ExFat, FileSystemType.Ntfs], Linux(new ProcessOutcome(0, Disks, string.Empty)).GetAvailableFileSystems());
    }

    [Fact]
    public async Task WindowsReadsWhatTheStorageCommandsSay()
    {
        const string json = """[{"Number":2,"HardwareId":"U|S","FriendlyName":" Stick ","Size":64000,"PartitionStyle":"GPT","DriveLetter":"E:","VolumeLabel":"Señal","IsVentoy":true},{"Number":3,"HardwareId":"|","FriendlyName":"","Size":1,"PartitionStyle":"RAW","DriveLetter":"","VolumeLabel":"","IsVentoy":false}]""";
        var drives = await Windows(new ProcessOutcome(0, json, string.Empty)).GetConnectedUsbDrivesAsync();
        Assert.Equal((@"\\.\PhysicalDrive2", "E:", @"E:\", "Stick", "Señal", true, PartitionStyle.Gpt), (drives[0].DevicePath, drives[0].DriveLetterOrMount, drives[0].DataPartitionMountPoint, drives[0].Name, drives[0].VolumeLabel, drives[0].IsVentoyInstalled, drives[0].ExistingPartitionStyle));
        Assert.Equal(("Disk 3", null, "USB Disk 3", null), (drives[1].DriveLetterOrMount, drives[1].DataPartitionMountPoint, drives[1].Name, drives[1].ExistingPartitionStyle));
        Assert.Empty(await Windows(new ProcessOutcome(0, "[]", string.Empty)).GetConnectedUsbDrivesAsync());
    }

    [Theory]
    [InlineData(1, "")]
    [InlineData(0, "")]
    [InlineData(0, "{}")]
    [InlineData(0, "[{}]")]
    [InlineData(0, """{"blockdevices":3}""")]
    public async Task AFailureIsNotTheSameAsHavingNoDrives(int code, string output)
    {
        var outcome = new ProcessOutcome(code, output, "reason");
        await Assert.ThrowsAsync<DriveDetectionException>(() => Linux(outcome).GetConnectedUsbDrivesAsync());
        await Assert.ThrowsAsync<DriveDetectionException>(() => Windows(outcome).GetConnectedUsbDrivesAsync());
    }

    private static LinuxDriveDetector Linux(ProcessOutcome outcome) => new(new FakeRunner(_ => outcome), tool => tool == "mkfs.ntfs");

    private static WindowsDriveDetector Windows(ProcessOutcome outcome) => new(new FakeRunner(_ => outcome));
}
