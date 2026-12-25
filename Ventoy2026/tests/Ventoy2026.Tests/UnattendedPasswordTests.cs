using Ventoy2026.Cli.Cli;
using Ventoy2026.Core.Localization;
using Ventoy2026.Core.Models;
using Ventoy2026.Core.Services;
using Xunit;

namespace Ventoy2026.Tests;

public sealed class UnattendedPasswordTests : IDisposable
{
    // Former public default, split so that it does not appear in the source.
    private const string FormerDefault = "Change" + "Me2026!";

    private readonly string _root = Path.Combine(Path.GetTempPath(), $"ventoy2026-password-{Guid.NewGuid():N}");
    private readonly UsbDriveInfo _drive;
    private readonly UnattendedService _service = new(new LocalizationService(AppLanguage.English));

    public UnattendedPasswordTests()
    {
        Directory.CreateDirectory(_root);
        _drive = new UsbDriveInfo
        {
            DevicePath = "/dev/sdb",
            DriveLetterOrMount = "E:",
            Name = "Password USB",
            DataPartitionMountPoint = _root,
            IsVentoyInstalled = true
        };
    }

    public static TheoryData<UnattendedOsFamily> Families => [.. Enum.GetValues<UnattendedOsFamily>()];

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Theory]
    [MemberData(nameof(Families))]
    public async Task Create_WithoutPassword_GeneratesADifferentOneEachTimeAndReportsIt(UnattendedOsFamily family)
    {
        var profile = NewProfile(family, password: string.Empty);

        var first = await _service.CreateAndAssignAsync(_drive, profile);
        var second = await _service.CreateAndAssignAsync(_drive, profile);
        var template = await ReadTemplateAsync(profile);

        Assert.True(first.Success);
        Assert.Equal(UnattendedPassword.GeneratedLength, first.GeneratedPassword!.Length);
        Assert.NotEqual(first.GeneratedPassword, second.GeneratedPassword);
        AssertTemplateUses(template, family, second.GeneratedPassword!);
        AssertNoKnownPassword(template);
        Assert.DoesNotContain(second.GeneratedPassword!, second.Message, StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(Families))]
    public async Task Create_WithOwnPassword_UsesItAndDoesNotReportIt(UnattendedOsFamily family)
    {
        var profile = NewProfile(family, "Mi-Clave-Propia-42");

        var result = await _service.CreateAndAssignAsync(_drive, profile);

        Assert.True(result.Success);
        Assert.Null(result.GeneratedPassword);
        AssertTemplateUses(await ReadTemplateAsync(profile), family, "Mi-Clave-Propia-42");
    }

    [Theory]
    [MemberData(nameof(Families))]
    public async Task Create_WithFormerDefault_IsRejectedAndWritesNothing(UnattendedOsFamily family)
    {
        var profile = NewProfile(family, FormerDefault);

        var result = await _service.CreateAndAssignAsync(_drive, profile);

        Assert.False(result.Success);
        Assert.Empty(Directory.EnumerateFileSystemEntries(_root));
        Assert.Throws<ArgumentException>(() => _service.GenerateScriptContent(profile));
        Assert.Throws<ArgumentException>(() => _service.GenerateScriptContent(profile with { Password = " " }));
    }

    [Fact]
    public async Task Create_DryRun_DoesNotReportAPasswordThatIsNotSaved()
    {
        var result = await _service.CreateAndAssignAsync(_drive, NewProfile(UnattendedOsFamily.Windows11, string.Empty), dryRun: true);

        Assert.True(result.Success);
        Assert.Null(result.GeneratedPassword);
        Assert.Empty(Directory.EnumerateFileSystemEntries(_root));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Ubuntu_AllowsPasswordOverSshOnlyWhenSshIsEnabled(bool ssh)
    {
        var template = _service.GenerateScriptContent(NewProfile(UnattendedOsFamily.UbuntuAutoinstall, "Mi-Clave-Propia-42") with { EnableSsh = ssh });

        Assert.Contains(ssh ? "allow-pw: true" : "allow-pw: false", template, StringComparison.Ordinal);
        Assert.Contains(ssh ? "install-server: true" : "install-server: false", template, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("--password", "--no-ssh")]
    [InlineData("--no-ssh", "--password")]
    [InlineData("--no-ssh", null)]
    public void Parser_WithoutPasswordValue_LeavesItEmptyAndKeepsTheOtherOptions(string first, string? second)
    {
        string[] args = ["unattended", "create", "--drive", "E:", "--image", "/a.iso", "--os", "ubuntu", first];
        var cmd = CommandLineParser.Parse(second is null ? args : [.. args, second]);

        Assert.Equal(string.Empty, cmd.Password);
        Assert.False(cmd.EnableSsh);
    }

    // Expected values come from "openssl passwd -6".
    [Theory]
    [InlineData("Hello world!", "saltstring", "$6$saltstring$svn8UoSVapNtMuq1ukKS4tPQd8iKwSMHWjl/O817G3uBnIFNjnQJuesI68u4OTLiBFdcbYEdFCoEOfaS35inz1")]
    [InlineData("Clave-7x", "abcdefgh", "$6$abcdefgh$VMcMqq9uZml2yQIzo/B0jP6QQkeA/i5m/xgL4mAfR0VRtNXLEhzox7e4vFCVyidtiX2wAdDHGhuDgbb9EYUtm1")]
    public void HashForLinux_MatchesOpenSsl(string password, string salt, string expected) =>
        Assert.Equal(expected, UnattendedPassword.HashForLinux(password, salt));

    private static UnattendedProfile NewProfile(UnattendedOsFamily family, string password) => new()
    {
        TargetImagePath = "/ISO/prueba.iso",
        OsFamily = family,
        Password = password
    };

    private Task<string> ReadTemplateAsync(UnattendedProfile profile) =>
        File.ReadAllTextAsync(Path.Combine(_root, "ventoy", "scripts", profile.GetDefaultScriptFileName()));

    private static void AssertTemplateUses(string template, UnattendedOsFamily family, string password)
    {
        if (family is not (UnattendedOsFamily.UbuntuAutoinstall or UnattendedOsFamily.FedoraKickstart))
        {
            Assert.Contains(password, template, StringComparison.Ordinal);
            return;
        }

        Assert.DoesNotContain(password, template, StringComparison.Ordinal);
        var hash = family == UnattendedOsFamily.FedoraKickstart
            ? template.Split("--password=")[1].Split(' ')[0]
            : template.Split('\n').Single(l => l.Contains("password: ", StringComparison.Ordinal)).Split('"')[1];
        Assert.Equal(hash, UnattendedPassword.HashForLinux(password, hash.Split('$')[2]));
    }

    private static void AssertNoKnownPassword(string template)
    {
        Assert.DoesNotContain(FormerDefault, template, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("REPLACE_WITH", template, StringComparison.OrdinalIgnoreCase);
    }
}
