using System.Text.Json.Nodes;
using Ventoy2026.Core.Localization;
using Ventoy2026.Core.Models;
using Ventoy2026.Core.Services;
using Xunit;

namespace Ventoy2026.Tests;

public sealed class UnattendedServiceTests : IDisposable
{
    private readonly string _tempRoot;
    private readonly UsbDriveInfo _drive;
    private readonly UnattendedService _service;

    public UnattendedServiceTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), $"ventoy2026-unattended-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempRoot);

        _drive = new UsbDriveInfo
        {
            DevicePath = "/dev/sdb",
            DriveLetterOrMount = "E:",
            Name = "Unattended USB",
            DataPartitionMountPoint = _tempRoot,
            IsVentoyInstalled = true
        };
        _service = new UnattendedService(new LocalizationService(AppLanguage.English));
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempRoot))
        {
            Directory.Delete(_tempRoot, recursive: true);
        }
    }

    [Theory]
    [InlineData("win11", UnattendedOsFamily.Windows11)]
    [InlineData("Windows11", UnattendedOsFamily.Windows11)]
    [InlineData("win10", UnattendedOsFamily.Windows10)]
    [InlineData("ubuntu", UnattendedOsFamily.UbuntuAutoinstall)]
    [InlineData("cloud-init", UnattendedOsFamily.UbuntuAutoinstall)]
    [InlineData("debian", UnattendedOsFamily.DebianPreseed)]
    [InlineData("preseed", UnattendedOsFamily.DebianPreseed)]
    [InlineData("fedora", UnattendedOsFamily.FedoraKickstart)]
    [InlineData("rhel", UnattendedOsFamily.FedoraKickstart)]
    public void UnattendedProfile_TryParseOsFamily_MapsAliases(string raw, UnattendedOsFamily expected)
    {
        var ok = UnattendedProfile.TryParseOsFamily(raw, out var actual);

        Assert.True(ok);
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void GenerateScriptContent_Windows11WithBypass_IncludesLabConfigAndEscapesXml()
    {
        var profile = new UnattendedProfile
        {
            TargetImagePath = "/Windows11_24H2.iso",
            OsFamily = UnattendedOsFamily.Windows11,
            ComputerName = "KORA-PC",
            Username = "admin",
            Password = "P@ss<1>&2",
            Locale = "es-ES",
            ProductKey = "XXXXX-YYYYY-ZZZZZ",
            BypassWin11Requirements = true
        };

        var xml = _service.GenerateScriptContent(profile);

        Assert.Contains("BypassTPMCheck", xml, StringComparison.Ordinal);
        Assert.Contains("BypassSecureBootCheck", xml, StringComparison.Ordinal);
        Assert.Contains("BypassRAMCheck", xml, StringComparison.Ordinal);
        Assert.Contains("<ComputerName>KORA-PC</ComputerName>", xml, StringComparison.Ordinal);
        Assert.Contains("<Key>XXXXX-YYYYY-ZZZZZ</Key>", xml, StringComparison.Ordinal);
        Assert.Contains("P@ss&lt;1&gt;&amp;2", xml, StringComparison.Ordinal);
    }

    [Fact]
    public void GenerateScriptContent_Windows10_OmitsWin11BypassBlock()
    {
        var profile = new UnattendedProfile
        {
            TargetImagePath = "/Win10.iso",
            OsFamily = UnattendedOsFamily.Windows10,
            Password = "Una-Clave-De-Prueba-7",
            BypassWin11Requirements = true
        };

        var xml = _service.GenerateScriptContent(profile);

        Assert.DoesNotContain("BypassTPMCheck", xml, StringComparison.Ordinal);
        Assert.Contains("<unattend", xml, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(UnattendedOsFamily.UbuntuAutoinstall, "#cloud-config", "install-server: true")]
    [InlineData(UnattendedOsFamily.DebianPreseed, "d-i debian-installer/locale", "ssh-server")]
    [InlineData(UnattendedOsFamily.FedoraKickstart, "clearpart --all --initlabel --drives=$disks", "openssh-server")]
    public void GenerateScriptContent_LinuxFamilies_EmitValidTemplates(
        UnattendedOsFamily family,
        string expectedHeader,
        string expectedSshToken)
    {
        var profile = new UnattendedProfile
        {
            TargetImagePath = "/ISO/linux.iso",
            OsFamily = family,
            ComputerName = "lab-node",
            Username = "croket",
            Password = "Una-Clave-De-Prueba-7",
            Locale = "es-ES",
            KeyboardLayout = "es",
            EnableSsh = true,
            AutoPartitionDisk = true
        };

        var content = _service.GenerateScriptContent(profile);

        Assert.Contains(expectedHeader, content, StringComparison.Ordinal);
        Assert.Contains(expectedSshToken, content, StringComparison.Ordinal);
        Assert.Contains("lab-node", content, StringComparison.Ordinal);
    }

    [Fact]
    public async Task CreateListAndRemoveAssignment_RoundTripsVentoyJsonAndScriptFile()
    {
        var profile = new UnattendedProfile
        {
            TargetImagePath = "/ISO/ubuntu-24.04.iso",
            OsFamily = UnattendedOsFamily.UbuntuAutoinstall,
            ComputerName = "kora-ubuntu",
            Username = "kora",
            TimeoutSeconds = 8
        };

        var createRes = await _service.CreateAndAssignAsync(_drive, profile);
        Assert.True(createRes.Success);

        var expectedScript = Path.Combine(_tempRoot, "ventoy", "scripts", profile.GetDefaultScriptFileName());
        Assert.True(File.Exists(expectedScript));

        var assignments = await _service.ListAssignmentsAsync(_drive);
        var entry = Assert.Single(assignments);
        Assert.Equal("/ISO/ubuntu-24.04.iso", entry.Image);
        Assert.Equal(8, entry.Timeout);
        Assert.Single(entry.Templates);

        // Removing deletes script and cleans auto_install section
        var removeRes = await _service.RemoveAssignmentAsync(_drive, "/ISO/ubuntu-24.04.iso", deleteScriptFile: true);
        Assert.True(removeRes.Success);
        Assert.False(File.Exists(expectedScript));
        Assert.Empty(await _service.ListAssignmentsAsync(_drive));

        var jsonPath = Path.Combine(_tempRoot, "ventoy", "ventoy.json");
        var root = JsonNode.Parse(await File.ReadAllTextAsync(jsonPath))!.AsObject();
        Assert.Null(root["auto_install"]);
    }
}
