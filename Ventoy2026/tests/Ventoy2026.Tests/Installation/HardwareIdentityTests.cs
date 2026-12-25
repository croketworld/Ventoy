using Ventoy2026.Core.Models;
using Ventoy2026.Core.Services;
using Ventoy2026.Core.Services.Installation;
using Xunit;

namespace Ventoy2026.Tests.Installation;

/// <summary>The Kingston DataTraveler 3.0 ends its serial number with 0x06 and 0x18.</summary>
public sealed class HardwareIdentityTests
{
    private const string Unique = @"USBSTOR\DISK&VEN_KINGSTON&PROD_DATATRAVELER_3.0&REV_0000\E0D5&0:PC";
    private const string Kingston = Unique + "|0000000005\u0006\u0018";

    [Theory]
    [InlineData(Unique + "|0000000005", Kingston, true)]
    [InlineData(Kingston, Unique + "|0000000005", true)]
    [InlineData(Kingston, Kingston, true)]
    [InlineData(Unique + "| 0000000005 ", Kingston, true)]
    [InlineData(Unique + "|0000000006", Kingston, false)]
    [InlineData(Unique + "|000000000", Kingston, false)]
    [InlineData(Unique + "1|0000000005", Kingston, false)]
    [InlineData(Unique + " |0000000005", Kingston, false)]
    [InlineData("|0000000005", Kingston, false)]
    [InlineData("0000000005", Kingston, false)]
    [InlineData(Unique, Kingston, false)]
    [InlineData(Unique + "|", Kingston, false)]
    [InlineData(Unique + "|", Unique + "|", false)]
    [InlineData(Unique + "|\u0006", Unique + "| \u0018", false)]
    [InlineData("", Kingston, false)]
    [InlineData(Kingston, null, false)]
    [InlineData(null, null, false)]
    public void OnlyTheSameDriveMatches(string? wanted, string? found, bool expected) =>
        Assert.Equal(expected, HardwareIdentity.Matches(wanted, found));

    [Fact]
    public async Task TheListShowsASerialNumberThatCanBeTyped()
    {
        const string windows = """[{"Number":2,"HardwareId":"U|0000000005\u0006\u0018","FriendlyName":"Stick","Size":64000,"PartitionStyle":"MBR","DriveLetter":"E:","VolumeLabel":"","IsVentoy":false}]""";
        const string linux = """{"blockdevices":[{"path":"/dev/sdb","tran":"usb","rm":true,"type":"disk","size":64000,"serial":"0000000005\u0006\u0018","wwn":"U"}]}""";

        var inWindows = await new WindowsDriveDetector(Answer(windows)).GetConnectedUsbDrivesAsync();
        var inLinux = await new LinuxDriveDetector(Answer(linux), _ => false).GetConnectedUsbDrivesAsync();

        Assert.Equal("U|0000000005", Assert.Single(inWindows).HardwareId);
        Assert.Equal("U|0000000005", Assert.Single(inLinux).HardwareId);
    }

    [Fact]
    public void ASecondReadingOfTheSameDrive_IsTheSameDevice()
    {
        var drive = new UsbDriveInfo { DevicePath = "2", DriveLetterOrMount = "E:", Name = "Stick", SizeBytes = 1, HardwareId = Kingston };

        Assert.True(drive.IsSameDevice(drive with { HardwareId = Unique + "|0000000005" }));
        Assert.False(drive.IsSameDevice(drive with { HardwareId = Unique + "|0000000006" }));
        Assert.False(drive.IsSameDevice(drive with { HardwareId = "other|0000000005" }));
    }

    private static FakeRunner Answer(string output) => new(_ => new ProcessOutcome(0, output, string.Empty));
}
