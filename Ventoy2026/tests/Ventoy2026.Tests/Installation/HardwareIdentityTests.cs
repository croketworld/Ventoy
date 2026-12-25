using Ventoy2026.Cli.Cli;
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
    [InlineData("|0000000005", "|0000000005", false)]
    [InlineData(" |0000000005", " |0000000005", false)]
    [InlineData(Kingston, Unique + "|", false)]
    public void OnlyTheSameDriveMatches(string? wanted, string? found, bool expected) =>
        Assert.Equal(expected, new ChosenDrive(wanted).Matches(Drive(found)));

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

    [Theory]
    [InlineData(Unique + "|", "Stick", 64000L, true)]
    [InlineData(Unique + "|\u0006 ", "Stick", 64000L, true)]
    [InlineData(Unique + "1|", "Stick", 64000L, false)]
    [InlineData(Unique + "|", "Stick 2", 64000L, false)]
    [InlineData(Unique + "|", "stick", 64000L, false)]
    [InlineData(Unique + "|", "Stick", 64001L, false)]
    [InlineData(Unique + "|", null, 64000L, false)]
    [InlineData(Unique + "|", "Stick", null, false)]
    [InlineData(Unique + "|0000000005", "Stick", 64000L, false)]
    [InlineData(Unique, "Stick", 64000L, false)]
    [InlineData("|", "Stick", 64000L, false)]
    public void WithoutSerialNumber_TheModelAndTheSizeCountToo(string? wanted, string? model, long? size, bool expected) =>
        Assert.Equal(expected, new ChosenDrive(wanted, model, size).Matches(Drive(Unique + "|")));

    [Theory]
    [InlineData("|S1", "|S1", "Stick", 64000L, true)]
    [InlineData("|S1", "|S1\u0006", "Stick", 64000L, true)]
    [InlineData("|S1", "|S2", "Stick", 64000L, false)]
    [InlineData("|S", "|S1", "Stick", 64000L, false)]
    [InlineData("|s1", "|S1", "Stick", 64000L, false)]
    [InlineData("S1", "|S1", "Stick", 64000L, false)]
    [InlineData("|S1", "|S1", "Stick 2", 64000L, false)]
    [InlineData("|S1", "|S1", "Stick", 64001L, false)]
    [InlineData("|S1", "|S1", null, 64000L, false)]
    [InlineData("|S1", "|S1", "Stick", null, false)]
    [InlineData("|S1", "U|S1", "Stick", 64000L, false)]
    [InlineData("U|S1", "|S1", "Stick", 64000L, false)]
    [InlineData("|", "|S1", "Stick", 64000L, false)]
    [InlineData("|S1", "|", "Stick", 64000L, false)]
    [InlineData("|\u0006", "|\u0006", "Stick", 64000L, false)]
    public void WithoutUniqueIdentifier_TheSerialNumberTheModelAndTheSizeCount(string wanted, string found, string? model, long? size, bool expected)
    {
        Assert.Equal(expected, new ChosenDrive(wanted, model, size).Matches(Drive(found)));
        Assert.False(new ChosenDrive(wanted, model, size).Matches(Drive(found) with { IsUsb = false }));
    }

    [Theory]
    [InlineData("""{"path":"/dev/sdb","tran":"usb","rm":true,"type":"disk","size":64000,"model":"Bob's Stick","serial":"S1","wwn":null}""", @"--hardware-id '|S1' --hardware-model 'Bob'\''s Stick' --hardware-size '64000'")]
    [InlineData("""{"path":"/dev/sdb","tran":"usb","rm":true,"type":"disk","size":64000,"model":"Stick","serial":"S1","wwn":"U"}""", "--hardware-id 'U|S1'")]
    [InlineData("""{"path":"/dev/sdb","tran":"usb","rm":true,"type":"disk","size":64000,"model":"Stick"}""", null)]
    [InlineData("""{"path":"/dev/sdb","tran":"mmc","rm":true,"type":"disk","size":64000,"model":"Card","serial":"S1"}""", null)]
    [InlineData("""{"path":"/dev/sdb","tran":"usb","rm":true,"type":"disk","size":64000,"model":"A\u001b[2J","serial":"S1"}""", null)]
    [InlineData("""{"path":"/dev/sdb","tran":"usb","rm":true,"type":"disk","size":64000,"model":"A\u202eB","serial":"S1"}""", null)]
    [InlineData("""{"path":"/dev/sdb","tran":"usb","rm":true,"type":"disk","size":64000,"model":"--$(reboot)","serial":"S1"}""", "--hardware-id '|S1' --hardware-model '--$(reboot)' --hardware-size '64000'")]
    public async Task OnLinux_TheListGivesTheOptionsToPaste(string disk, string? expected)
    {
        var drives = await new LinuxDriveDetector(Answer($$"""{"blockdevices":[{{disk}}]}"""), _ => false).GetConnectedUsbDrivesAsync();
        Assert.Equal(expected, ChosenDrive.GetShellArguments(Assert.Single(drives)));
    }

    [Theory]
    [InlineData("|", "|")]
    [InlineData(null, null)]
    [InlineData(Unique + "|", Kingston)]
    public void WithoutUniqueIdentifier_OrWithOnlyOneSerialNumber_ItIsRefused(string? wanted, string? found) =>
        Assert.False(new ChosenDrive(wanted, "Stick", 64000).Matches(Drive(found)));

    [Theory]
    [InlineData(Kingston, 2)]
    [InlineData(Unique + "|", 6)]
    [InlineData("|0000000005", 6)]
    [InlineData(null, 6)]
    public void TheWindowAsksForTheDriveItShows(string? hardwareId, int count)
    {
        var drive = Drive(hardwareId);
        var arguments = ChosenDrive.GetArguments(drive);
        var command = CommandLineParser.Parse(["install", "--drive", "E:", .. arguments]);

        Assert.Equal(count, arguments.Count);
        Assert.Equal(hardwareId is not null, new ChosenDrive(command.HardwareId, command.HardwareModel, command.HardwareSize).Matches(drive));
    }

    [Theory]
    [InlineData("-1")]
    [InlineData("64 GB")]
    [InlineData("")]
    public void AWrongSizeIsAnError(string size) =>
        Assert.Equal(CliCommandKind.Error, CommandLineParser.Parse(["install", "--drive", "E:", "--hardware-size", size]).Kind);

    [Fact]
    public void ASecondReadingOfTheSameDrive_IsTheSameDevice()
    {
        var drive = new UsbDriveInfo { DevicePath = "2", DriveLetterOrMount = "E:", Name = "Stick", SizeBytes = 1, HardwareId = Kingston };

        Assert.True(drive.IsSameDevice(drive with { HardwareId = Unique + "|0000000005" }));
        Assert.False(drive.IsSameDevice(drive with { HardwareId = Unique + "|0000000006" }));
        Assert.False(drive.IsSameDevice(drive with { HardwareId = "other|0000000005" }));
        Assert.False(drive.IsSameDevice(drive with { IsUsb = true }));
    }

    private static UsbDriveInfo Drive(string? hardwareId) =>
        new() { DevicePath = "2", DriveLetterOrMount = "E:", Name = "Stick", SizeBytes = 64000, HardwareId = hardwareId, IsUsb = true };

    private static FakeRunner Answer(string output) => new(_ => new ProcessOutcome(0, output, string.Empty));
}
