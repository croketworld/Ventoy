using System.Text.Json.Nodes;
using Ventoy2026.Core.Localization;
using Ventoy2026.Core.Models;
using Ventoy2026.Core.Services;
using Xunit;

namespace Ventoy2026.Tests;

public sealed class VentoyImageManagerTests : IDisposable
{
    private readonly string _tempRoot;
    private readonly string _usbMount;
    private readonly string _sourceDir;
    private readonly VentoyImageManager _manager;
    private readonly UsbDriveInfo _drive;

    public VentoyImageManagerTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), $"ventoy2026-img-tests-{Guid.NewGuid():N}");
        _usbMount = Path.Combine(_tempRoot, "usb");
        _sourceDir = Path.Combine(_tempRoot, "src");
        Directory.CreateDirectory(_usbMount);
        Directory.CreateDirectory(_sourceDir);

        _manager = new VentoyImageManager(new LocalizationService(AppLanguage.English));
        _drive = new UsbDriveInfo
        {
            DevicePath = "/dev/sdb",
            DriveLetterOrMount = "E:",
            Name = "Test USB",
            DataPartitionMountPoint = _usbMount,
            SizeBytes = 32L * 1024 * 1024 * 1024,
            IsVentoyInstalled = true
        };
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempRoot))
        {
            Directory.Delete(_tempRoot, recursive: true);
        }
    }

    [Theory]
    [InlineData("ubuntu-24.04.iso", true)]
    [InlineData("winpe.WIM", true)]
    [InlineData("memtest.img", true)]
    [InlineData("windows.vhd", true)]
    [InlineData("windows.vhdx", true)]
    [InlineData("shell.efi", true)]
    [InlineData("readme.txt", false)]
    [InlineData("archive.zip", false)]
    [InlineData("", false)]
    public void VentoyImageFormats_IsSupported_ValidatesExtensions(string fileName, bool expected)
    {
        Assert.Equal(expected, VentoyImageFormats.IsSupported(fileName));
    }

    [Theory]
    [InlineData(@"ISO\ubuntu.iso", "/ISO/ubuntu.iso")]
    [InlineData("//ISO//debian.iso", "/ISO/debian.iso")]
    [InlineData("win11.iso", "/win11.iso")]
    public void VentoyImageFormats_NormalizeVentoyPath_NormalizesSlashes(string raw, string expected)
    {
        Assert.Equal(expected, VentoyImageFormats.NormalizeVentoyPath(raw));
    }

    [Fact]
    public async Task AddImageAsync_CopiesFileRegistersOrderAndAlias()
    {
        var isoPath = Path.Combine(_sourceDir, "ubuntu-24.04.iso");
        await File.WriteAllBytesAsync(isoPath, new byte[2048]);

        var result = await _manager.AddImageAsync(
            _drive,
            isoPath,
            targetSubFolder: "ISO",
            menuAlias: "Ubuntu 24.04 LTS");

        Assert.True(result.Success);
        Assert.True(File.Exists(Path.Combine(_usbMount, "ISO", "ubuntu-24.04.iso")));

        var images = await _manager.ListImagesAsync(_drive);
        var img = Assert.Single(images);
        Assert.Equal("/ISO/ubuntu-24.04.iso", img.RelativePath);
        Assert.Equal("Ubuntu 24.04 LTS", img.Alias);
        Assert.Equal(1, img.OrderIndex);
    }

    [Fact]
    public async Task AddImageAsync_RejectsUnsupportedExtension()
    {
        var txtPath = Path.Combine(_sourceDir, "notes.txt");
        await File.WriteAllTextAsync(txtPath, "hello");

        var result = await _manager.AddImageAsync(_drive, txtPath);

        Assert.False(result.Success);
        Assert.Equal(1, result.ExitCode);
    }

    [Fact]
    public async Task SaveBootMenuConfigAsync_PreservesExistingPluginsAndCustomControls()
    {
        var ventoyDir = Path.Combine(_usbMount, "ventoy");
        Directory.CreateDirectory(ventoyDir);
        var jsonPath = Path.Combine(ventoyDir, "ventoy.json");

        await File.WriteAllTextAsync(jsonPath, """
        {
          "theme": {
            "file": "/ventoy/theme/theme.txt"
          },
          "auto_install": [
            { "image": "/Win11.iso", "template": ["/ventoy/scripts/win11.xml"] }
          ],
          "control": [
            { "VTOY_LINUX_REMOUNT": "1" },
            { "VTOY_MENU_TIMEOUT": "5" }
          ]
        }
        """);

        var config = new VentoyBootMenuConfig
        {
            ImageOrder = ["/Win11.iso", "/ISO/ubuntu.iso", "/Win11.iso"],
            Aliases = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["/ISO/ubuntu.iso"] = "Ubuntu LTS"
            },
            DefaultImage = "/Win11.iso",
            MenuTimeoutSeconds = 12,
            DefaultMenuMode = VentoyMenuMode.TreeView
        };

        var saveResult = await _manager.SaveBootMenuConfigAsync(_drive, config);
        Assert.True(saveResult.Success);

        var root = JsonNode.Parse(await File.ReadAllTextAsync(jsonPath))!.AsObject();
        Assert.NotNull(root["theme"]);
        Assert.NotNull(root["auto_install"]);

        var imageList = root["image_list"]!.AsArray().Select(n => n!.GetValue<string>()).ToList();
        Assert.Equal(["/Win11.iso", "/ISO/ubuntu.iso"], imageList);

        var loaded = await _manager.LoadBootMenuConfigAsync(_drive);
        Assert.Equal("/Win11.iso", loaded.DefaultImage);
        Assert.Equal(12, loaded.MenuTimeoutSeconds);
        Assert.Equal(VentoyMenuMode.TreeView, loaded.DefaultMenuMode);
        Assert.Equal("Ubuntu LTS", loaded.Aliases["/ISO/ubuntu.iso"]);

        // Ensure preserved user control key was kept
        var controlKeys = root["control"]!.AsArray().Select(n => n!.AsObject().First().Key).ToList();
        Assert.Contains("VTOY_LINUX_REMOUNT", controlKeys);
    }

    [Fact]
    public async Task RemoveImageAsync_DeletesFileAndCleansConfig()
    {
        var isoPath = Path.Combine(_sourceDir, "debian.iso");
        await File.WriteAllBytesAsync(isoPath, new byte[1024]);
        await _manager.AddImageAsync(_drive, isoPath, targetSubFolder: "ISO", menuAlias: "Debian");

        var cfg = await _manager.LoadBootMenuConfigAsync(_drive);
        cfg.DefaultImage = "/ISO/debian.iso";
        await _manager.SaveBootMenuConfigAsync(_drive, cfg);

        var removeResult = await _manager.RemoveImageAsync(_drive, "/ISO/debian.iso");

        Assert.True(removeResult.Success);
        Assert.False(File.Exists(Path.Combine(_usbMount, "ISO", "debian.iso")));

        var updated = await _manager.LoadBootMenuConfigAsync(_drive);
        Assert.Empty(updated.ImageOrder);
        Assert.Empty(updated.Aliases);
        Assert.Null(updated.DefaultImage);
    }

    [Fact]
    public async Task ListImagesAsync_SkipsVentoyDirectoryAndRespectsExplicitOrder()
    {
        Directory.CreateDirectory(Path.Combine(_usbMount, "ventoy"));
        Directory.CreateDirectory(Path.Combine(_usbMount, "ISO"));

        await File.WriteAllBytesAsync(Path.Combine(_usbMount, "ventoy", "croket-support.iso"), new byte[128]);
        await File.WriteAllBytesAsync(Path.Combine(_usbMount, "ISO", "a-first.iso"), new byte[256]);
        await File.WriteAllBytesAsync(Path.Combine(_usbMount, "ISO", "z-last.iso"), new byte[512]);

        await _manager.SaveBootMenuConfigAsync(_drive, new VentoyBootMenuConfig
        {
            ImageOrder = ["/ISO/z-last.iso", "/ISO/a-first.iso"]
        });

        var images = await _manager.ListImagesAsync(_drive);

        Assert.Equal(2, images.Count);
        Assert.Equal("/ISO/z-last.iso", images[0].RelativePath);
        Assert.Equal(1, images[0].OrderIndex);
        Assert.Equal("/ISO/a-first.iso", images[1].RelativePath);
        Assert.Equal(2, images[1].OrderIndex);
    }
}
