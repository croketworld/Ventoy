using System.Text.Json.Nodes;
using Ventoy2026.Core.Localization;
using Ventoy2026.Core.Models;
using Ventoy2026.Core.Services;
using Xunit;

namespace Ventoy2026.Tests.Installation;

public sealed class DriveFilesTests : IDisposable
{
    private static readonly string[] AllImages = ["/ISO/a.iso", "/ISO/b.iso", "/c.vtoy"];
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("ventoy2026-files-");
    private readonly VentoyImageManager _images = new(new LocalizationService(AppLanguage.English));
    private readonly UnattendedService _unattended = new(new LocalizationService(AppLanguage.English));
    private readonly UsbDriveInfo _drive;
    private readonly string _json;

    public DriveFilesTests()
    {
        _drive = new UsbDriveInfo { DevicePath = "/dev/sdx", DriveLetterOrMount = "/dev/sdx", DataPartitionMountPoint = _folder.FullName, Name = "Not real", SizeBytes = 1, IsVentoyInstalled = true };
        _json = Path.Combine(_folder.FullName, "ventoy", "ventoy.json");
        Directory.CreateDirectory(Path.GetDirectoryName(_json)!);
        foreach (var image in AllImages)
        {
            WriteImage(image);
        }
    }

    [Fact]
    public async Task AddingAnImageDoesNotHideTheOthers()
    {
        var source = Path.Combine(_folder.FullName, "ventoy", "new.iso");
        await File.WriteAllTextAsync(source, "new");
        Assert.True((await _images.AddImageAsync(_drive, source, "ISO")).Success);
        Assert.False(Read().ContainsKey("image_list"));

        await File.WriteAllTextAsync(_json, """{"image_list":["/ISO/a.iso"]}""");
        Assert.True((await _images.AddImageAsync(_drive, source, "ISO")).Success);
        Assert.Equal(["/ISO/a.iso", "/ISO/new.iso"], ReadList());
        Assert.Empty(_folder.GetFiles("*.part", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task AnOrderKeepsWhatWasVisibleAndTheRealNames()
    {
        var config = new VentoyBootMenuConfig { ImageOrder = ["/iso/B.ISO"] };
        Assert.True((await _images.SaveBootMenuConfigAsync(_drive, config)).Success);
        Assert.Equal(["/ISO/b.iso", "/c.vtoy", "/ISO/a.iso"], ReadList().OrderBy(path => path == "/ISO/b.iso" ? 0 : path == "/c.vtoy" ? 1 : 2));
        Assert.Equal("/ISO/b.iso", ReadList()[0]);

        await File.WriteAllTextAsync(_json, """{"image_blacklist":["/ISO/a.iso"]}""");
        Assert.True((await _images.SaveBootMenuConfigAsync(_drive, config)).Success);
        Assert.Equal(["/ISO/b.iso", "/c.vtoy"], ReadList());
        Assert.False(Read().ContainsKey("image_blacklist"));
    }

    [Fact]
    public async Task WhatIsNotManagedHereIsKept()
    {
        await File.WriteAllTextAsync(_json, """{"theme":{"file":"/x"},"control":[{"VTOY_MENU_TIMEOUT":"5","VTOY_MENU_LANGUAGE":"es_ES"}],"menu_alias":[{"dir":"/ISO","alias":"Folder"},{"image":3}]}""");
        var config = await _images.LoadBootMenuConfigAsync(_drive);
        config.Aliases["/ISO/a.iso"] = "Año \"nuevo\" + más";
        Assert.True((await _images.SaveBootMenuConfigAsync(_drive, config)).Success);

        // The boot menu does not understand escaped letters.
        var text = await File.ReadAllTextAsync(_json);
        Assert.Contains("Año 'nuevo' + más", text, StringComparison.Ordinal);
        Assert.DoesNotContain('\\', text);
        Assert.Contains("VTOY_MENU_LANGUAGE", text, StringComparison.Ordinal);
        Assert.Contains("\"dir\": \"/ISO\"", text, StringComparison.Ordinal);
        Assert.True(Read().ContainsKey("theme"));
    }

    [Theory]
    [InlineData("{ broken")]
    [InlineData("[]")]
    public async Task ABrokenConfigurationIsNeverOverwritten(string content)
    {
        await File.WriteAllTextAsync(_json, content);
        await Assert.ThrowsAsync<VentoyConfigurationException>(() => _images.SaveBootMenuConfigAsync(_drive, new VentoyBootMenuConfig()));
        await Assert.ThrowsAsync<VentoyConfigurationException>(() => _images.RemoveImageAsync(_drive, "/ISO/a.iso"));
        await Assert.ThrowsAsync<VentoyConfigurationException>(() => _unattended.CreateAndAssignAsync(_drive, Profile()));
        await Assert.ThrowsAsync<VentoyConfigurationException>(() => _unattended.ListAssignmentsAsync(_drive));
        Assert.Equal(content, await File.ReadAllTextAsync(_json));
        Assert.True(File.Exists(Path.Combine(_folder.FullName, "ISO", "a.iso")));
        Assert.False(Directory.Exists(Path.Combine(_folder.FullName, "ventoy", "scripts")));
    }

    [Fact]
    public async Task OnlyImagesInsideTheDriveAreRemoved()
    {
        await File.WriteAllTextAsync(_json, "{}");
        Assert.False((await _images.RemoveImageAsync(_drive, "/ventoy/ventoy.json")).Success);
        var outside = _folder.FullName + "-other.iso";
        await File.WriteAllTextAsync(outside, "x");
        try
        {
            Assert.False((await _images.RemoveImageAsync(_drive, $"/../{Path.GetFileName(outside)}")).Success);
            Assert.True(File.Exists(outside));
        }
        finally
        {
            File.Delete(outside);
        }

        await Assert.ThrowsAsync<VentoyConfigurationException>(() => _images.ListImagesAsync(_drive with { DataPartitionMountPoint = null }));
    }

    [Fact]
    public async Task OnlyTheScriptsOfThisProgramAreDeleted()
    {
        var mine = Path.Combine(_folder.FullName, "ventoy", "my.cfg");
        await File.WriteAllTextAsync(mine, "mine");
        await File.WriteAllTextAsync(_json, """{"auto_install":[{"image":"/ISO/b.iso","template":"/ventoy/my.cfg","timeout":"7"},{"parent":"/ISO","template":"/ventoy/scripts/a_ubuntu_user-data.yaml"}]}""");
        Assert.Equal(7, Assert.Single(await _unattended.ListAssignmentsAsync(_drive)).Timeout);
        Assert.True((await _unattended.CreateAndAssignAsync(_drive, Profile())).Success);
        Assert.True((await _unattended.RemoveAssignmentAsync(_drive, "/ISO/a.iso")).Success);
        Assert.True((await _unattended.RemoveAssignmentAsync(_drive, "/ISO/b.iso")).Success);
        Assert.True(File.Exists(mine));
        Assert.True(File.Exists(Path.Combine(_folder.FullName, "ventoy", "scripts", "a_ubuntu_user-data.yaml")));
    }

    [Theory]
    [InlineData(UnattendedOsFamily.UbuntuAutoinstall, "interactive-sections", "layout:\n      name", "timezone: \"Europe/Madrid\"")]
    [InlineData(UnattendedOsFamily.DebianPreseed, "installer asks", "partman", "d-i time/zone string Europe/Madrid")]
    [InlineData(UnattendedOsFamily.FedoraKickstart, "installer asks", "part --", "timezone Europe/Madrid --utc")]
    public void WithoutAutomaticPartitionsTheDiskIsNotTouched(UnattendedOsFamily family, string expected, string forbidden, string timeZone)
    {
        var script = _unattended.GenerateScriptContent(Profile() with { OsFamily = family, AutoPartitionDisk = false }).Replace("\r\n", "\n", StringComparison.Ordinal);
        Assert.Contains(expected, script, StringComparison.Ordinal);
        Assert.DoesNotContain(forbidden, script, StringComparison.Ordinal);
        Assert.Contains(timeZone, script, StringComparison.Ordinal);
    }

    [Fact]
    public void WindowsUsesTheChosenKeyboardAndTimeZone()
    {
        var script = _unattended.GenerateScriptContent(Profile() with { OsFamily = UnattendedOsFamily.Windows11, Locale = "en-GB", KeyboardLayout = "es", TimeZone = "Europe/London" });
        Assert.Contains("<InputLocale>es-ES</InputLocale>", script, StringComparison.Ordinal);
        Assert.Contains("<UserLocale>en-GB</UserLocale>", script, StringComparison.Ordinal);
        Assert.Contains("<TimeZone>GMT Standard Time</TimeZone>", script, StringComparison.Ordinal);
    }

    [Fact]
    public async Task WrongValuesAreRefusedBeforeWriting()
    {
        var good = Profile();
        UnattendedProfile[] wrong =
        [
            good with { ComputerName = "two words" },
            good with { ComputerName = "PC\n" },
            good with { Username = "Marta" },
            good with { Username = "a: b" },
            good with { Password = "a\nb-long-password" },
            good with { Locale = "spanish" },
            good with { KeyboardLayout = "es\"" },
            good with { TimeZone = "Moon/Sea" },
            good with { OsFamily = UnattendedOsFamily.Windows10, ComputerName = "SIXTEEN-LETTERS-" },
            good with { OsFamily = UnattendedOsFamily.Windows10, Username = "a/b" }
        ];
        foreach (var profile in wrong)
        {
            Assert.False((await _unattended.CreateAndAssignAsync(_drive, profile)).Success, profile.ToString());
        }

        Assert.False(File.Exists(_json));
    }

    public void Dispose() => _folder.Delete(recursive: true);

    private static UnattendedProfile Profile() => new()
    {
        TargetImagePath = "/ISO/a.iso",
        OsFamily = UnattendedOsFamily.UbuntuAutoinstall,
        Password = "Una frase larga 7319"
    };

    private JsonObject Read() => JsonNode.Parse(File.ReadAllText(_json))!.AsObject();

    private List<string> ReadList() => [.. Read()["image_list"]!.AsArray().Select(node => node!.GetValue<string>())];

    private void WriteImage(string path)
    {
        var full = Path.Combine(_folder.FullName, path.TrimStart('/'));
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, "x");
    }
}
