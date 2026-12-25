using System.Net;
using System.Security.Cryptography;
using System.Text;
using Ventoy2026.Core.Localization;
using Ventoy2026.Core.Models;
using Ventoy2026.Core.Services;
using Xunit;

namespace Ventoy2026.Tests;

public sealed class IsoCatalogAndLocalizationTests : IDisposable
{
    private readonly string _tempRoot;

    public IsoCatalogAndLocalizationTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), $"ventoy2026-cat-loc-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempRoot);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempRoot))
        {
            Directory.Delete(_tempRoot, recursive: true);
        }
    }

    // ── Phase 5A: Official ISO Catalog & SHA-256 Verification ────────────────

    [Fact]
    public void IsoCatalog_ContainsBundledCroketIsosAndCategories()
    {
        var loc = new LocalizationService(AppLanguage.English);
        var imgMgr = new VentoyImageManager(loc);
        var catalog = new IsoCatalogService(loc, imgMgr);

        var all = catalog.GetCatalog();
        Assert.Equal(9, all.Count);
        Assert.DoesNotContain(all, e => e.IsBundledCroketIso || e.Category == IsoCategory.Windows);

        var repair = catalog.FindById("croket-it-repair-2026");
        var support = catalog.FindById("croket-support-2026");

        Assert.NotNull(repair);
        Assert.True(repair!.IsBundledCroketIso);
        Assert.Equal("CroketWorld-IT-Repair-2026.iso", repair.FileName);

        Assert.NotNull(support);
        Assert.True(support!.IsBundledCroketIso);
        Assert.Equal("ventoy", support.DefaultFolder);

        var linuxDesktop = catalog.GetCatalog(IsoCategory.LinuxDesktop);
        Assert.NotEmpty(linuxDesktop);
        Assert.All(linuxDesktop, e => Assert.Equal(IsoCategory.LinuxDesktop, e.Category));
    }

    [Fact]
    public void IsoCatalog_OfferedEntriesHaveChecksumAndOfficialSource()
    {
        var loc = new LocalizationService(AppLanguage.English);
        var all = new IsoCatalogService(loc, new VentoyImageManager(loc)).GetCatalog();

        Assert.All(all, e =>
        {
            Assert.Matches("^[0-9a-f]{64}$", e.ChecksumSha256);
            Assert.EndsWith("/" + e.FileName, e.OfficialDownloadUrl, StringComparison.Ordinal);
            Assert.StartsWith("https://", e.OfficialDownloadUrl, StringComparison.Ordinal);
            Assert.StartsWith("https://", e.ChecksumSourceUrl, StringComparison.Ordinal);
        });
        Assert.Equal(all.Count, all.Select(e => e.ChecksumSha256).Distinct().Count());
    }

    [Theory]
    [InlineData("croket-it-repair-2026")]
    [InlineData("croket-support-2026")]
    [InlineData("windows-11-24h2-es")]
    public async Task IsoCatalog_DownloadAndInstallAsync_RejectsUnavailableIsoWithoutNetworkOrFiles(string id)
    {
        var usbMount = Path.Combine(_tempRoot, "usb-unavailable");
        Directory.CreateDirectory(usbMount);
        var drive = new UsbDriveInfo { DevicePath = "/dev/sdb", DriveLetterOrMount = "E:", Name = "USB", DataPartitionMountPoint = usbMount, IsVentoyInstalled = true };
        var loc = new LocalizationService(AppLanguage.English);
        using var handler = new StubHttpMessageHandler(_ => throw new InvalidOperationException("No request expected."));
        using var http = new HttpClient(handler);
        var catalog = new IsoCatalogService(loc, new VentoyImageManager(loc), http);

        foreach (var dryRun in new[] { true, false })
        {
            var result = await catalog.DownloadAndInstallAsync(new CatalogDownloadRequest(drive, [id], DryRun: dryRun));
            Assert.False(result.Success);
        }

        Assert.Empty(Directory.GetFileSystemEntries(usbMount));
    }

    [Fact]
    public async Task IsoCatalog_DownloadAndInstallAsync_VerifiesSha256AndInsertsAtTop()
    {
        var usbMount = Path.Combine(_tempRoot, "usb-ok");
        Directory.CreateDirectory(usbMount);
        var drive = new UsbDriveInfo
        {
            DevicePath = "/dev/sdb",
            DriveLetterOrMount = "E:",
            Name = "Catalog USB",
            DataPartitionMountPoint = usbMount,
            IsVentoyInstalled = true
        };

        var loc = new LocalizationService(AppLanguage.English);
        var imgMgr = new VentoyImageManager(loc);

        // Pre-seed an existing image in ventoy.json
        await imgMgr.SaveBootMenuConfigAsync(drive, new VentoyBootMenuConfig
        {
            ImageOrder = ["/Existing.iso"]
        });

        using var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new ByteArrayContent(Encoding.UTF8.GetBytes("test-iso"))
        });
        using var http = new HttpClient(handler);

        var payload = Encoding.UTF8.GetBytes("test-iso");
        var entry = new IsoCatalogService(loc, imgMgr, http).FindById("alpine-3.25-extended")!
            with { ChecksumSha256 = Convert.ToHexStringLower(SHA256.HashData(payload)) };
        var catalog = new IsoCatalogService(loc, imgMgr, http, [entry]);
        var result = await catalog.DownloadAndInstallAsync(new CatalogDownloadRequest(
            Drive: drive,
            OrderedCatalogIds: ["alpine-3.25-extended"],
            TargetFolder: "ISO",
            InsertPosition: IsoInsertPosition.Top,
            VerifySha256: true,
            DryRun: false));

        Assert.True(result.Success, result.Message);
        Assert.True(File.Exists(Path.Combine(usbMount, "ISO", entry.FileName)));

        var menu = await imgMgr.LoadBootMenuConfigAsync(drive);
        Assert.Equal([$"/ISO/{entry.FileName}", "/Existing.iso"], menu.ImageOrder);
        Assert.Equal(entry.SuggestedAlias, menu.Aliases[$"/ISO/{entry.FileName}"]);
    }

    [Fact]
    public async Task IsoCatalog_DownloadAndInstallAsync_FailsOnSha256Mismatch()
    {
        var usbMount = Path.Combine(_tempRoot, "usb-bad-sha");
        Directory.CreateDirectory(usbMount);
        var drive = new UsbDriveInfo
        {
            DevicePath = "/dev/sdb",
            DriveLetterOrMount = "E:",
            Name = "Catalog USB",
            DataPartitionMountPoint = usbMount,
            IsVentoyInstalled = true
        };

        var loc = new LocalizationService(AppLanguage.English);
        var imgMgr = new VentoyImageManager(loc);
        using var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new ByteArrayContent(Encoding.UTF8.GetBytes("corrupted-iso-payload"))
        });
        using var http = new HttpClient(handler);

        var catalog = new IsoCatalogService(loc, imgMgr, http);
        var result = await catalog.DownloadAndInstallAsync(new CatalogDownloadRequest(
            Drive: drive,
            OrderedCatalogIds: ["debian-12-netinst"],
            VerifySha256: true,
            DryRun: false));

        Assert.False(result.Success);
        Assert.Contains("SHA-256 mismatch", result.Message, StringComparison.Ordinal);
        Assert.Empty(Directory.GetFiles(usbMount, "*", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task IsoCatalog_DownloadAndInstallAsync_RejectsUnknownIdAndEmptySelection()
    {
        var loc = new LocalizationService(AppLanguage.English);
        var catalog = new IsoCatalogService(loc, new VentoyImageManager(loc));
        var drive = new UsbDriveInfo
        {
            DevicePath = "/dev/sdb",
            DriveLetterOrMount = "/dev/sdb",
            Name = "USB",
            IsVentoyInstalled = true
        };

        var emptyRes = await catalog.DownloadAndInstallAsync(new CatalogDownloadRequest(drive, [], DryRun: true));
        Assert.False(emptyRes.Success);

        var unknownRes = await catalog.DownloadAndInstallAsync(new CatalogDownloadRequest(drive, ["non-existent-iso"], DryRun: true));
        Assert.False(unknownRes.Success);
    }

    // ── Phase 5B: Extensible Translations (.json & .crkwtranslation) ─────────

    [Fact]
    public void TranslationLoader_RoundTripsCrkwTranslationAndJson()
    {
        var original = new TranslationPack(
            LocaleCode: "it-IT",
            DisplayName: "Italiano (Italia)",
            Author: "CroketWorld QA",
            Version: "1.2.0",
            FallbackLocale: "es-ES",
            Format: TranslationPackFormat.CrkwTranslation,
            SourceFilePath: null,
            Strings: new Dictionary<string, string>
            {
                ["menu.main.install"] = "Installa",
                ["menu.bye"] = "Arrivederci\nA presto!"
            });

        var crkwText = TranslationLoader.SerializeToCrkwTranslation(original);
        var parsedCrkw = TranslationLoader.ParseCrkwTranslation(crkwText);

        Assert.Equal("it-IT", parsedCrkw.LocaleCode);
        Assert.Equal("Italiano (Italia)", parsedCrkw.DisplayName);
        Assert.Equal("es-ES", parsedCrkw.FallbackLocale);
        Assert.Equal(TranslationPackFormat.CrkwTranslation, parsedCrkw.Format);
        Assert.Equal("Installa", parsedCrkw.Strings["menu.main.install"]);
        Assert.Equal("Arrivederci\nA presto!", parsedCrkw.Strings["menu.bye"]);

        var jsonText = TranslationLoader.SerializeToJson(original);
        var parsedJson = TranslationLoader.ParseJsonPack(jsonText);

        Assert.Equal("it-IT", parsedJson.LocaleCode);
        Assert.Equal(TranslationPackFormat.Json, parsedJson.Format);
        Assert.Equal("Installa", parsedJson.Strings["menu.main.install"]);
    }

    [Fact]
    public void LocalizationService_ImportsExternalPackAndFallsBackMissingKeys()
    {
        var transDir = Path.Combine(_tempRoot, "translations");
        var sourceFile = Path.Combine(_tempRoot, "ja-JP.crkwtranslation");
        File.WriteAllText(sourceFile, """
            # CRKWTRANSLATION v1
            @locale: ja-JP
            @name: 日本語 (Japan)
            @author: CroketWorld Test
            @version: 1.0.0
            @fallback: en-GB
            ---
            menu.main.install = インストール
            """);

        var loc = new LocalizationService(AppLanguage.Spanish, transDir);
        var imported = loc.ImportExternalPack(sourceFile, transDir);

        Assert.Equal("ja-JP", imported.LocaleCode);
        Assert.True(loc.TrySetLanguage("ja-JP"));
        Assert.Equal("インストール", loc.T("menu.main.install"));
        // Missing key resolves via FallbackLocale (en-GB)
        Assert.Equal("Exit", loc.T("menu.main.exit"));

        var exportedPath = Path.Combine(_tempRoot, "out", "ja-JP.json");
        loc.ExportPack("ja-JP", exportedPath);
        Assert.True(File.Exists(exportedPath));
    }

    private sealed class StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> handler) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(handler(request));
    }
}
