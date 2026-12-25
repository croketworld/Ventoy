using System.Net;
using Ventoy2026.Cli.Cli;
using Ventoy2026.Core.Localization;
using Ventoy2026.Core.Models;
using Ventoy2026.Core.Services;
using Xunit;

namespace Ventoy2026.Tests.Installation;

public sealed class CatalogFailureTests : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("ventoy2026-catalog-");
    private readonly LocalizationService _loc = new(AppLanguage.English);

    [Fact]
    public async Task WithoutNetworkItSaysSoAndLeavesNothing()
    {
        var result = await DownloadAsync(() => throw new HttpRequestException("no network"));
        Assert.False(result.Success);
        Assert.Contains("no network", result.Message, StringComparison.Ordinal);
        Assert.Empty(_folder.GetFiles("*", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task AFileThatDoesNotFitIsNotStarted()
    {
        var result = await DownloadAsync(() =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent([1]) };
            response.Content.Headers.ContentLength = long.MaxValue;
            return response;
        });
        Assert.False(result.Success);
        Assert.Contains("does not fit", result.Message, StringComparison.Ordinal);
        Assert.Empty(_folder.GetFiles("*", SearchOption.AllDirectories));
    }

    [Theory]
    [InlineData("list", "--category", "games")]
    [InlineData("download", "--position", "middle")]
    public void WrongValuesAreRefused(string command, string option, string value) =>
        Assert.Equal(CliCommandKind.Error, CommandLineParser.Parse(["catalog", command, option, value]).Kind);

    [Theory]
    [InlineData("top", IsoInsertPosition.Top)]
    [InlineData("bottom", IsoInsertPosition.Bottom)]
    public void ThePositionIsRead(string value, IsoInsertPosition expected) =>
        Assert.Equal(expected, CommandLineParser.Parse(["catalog", "download", "--position", value]).CatalogInsertPosition);

    public void Dispose() => _folder.Delete(recursive: true);

    private async Task<OperationResult> DownloadAsync(Func<HttpResponseMessage> answer)
    {
        using var handler = new AnswerHandler(answer);
        using var http = new HttpClient(handler);
        var catalog = new IsoCatalogService(_loc, new VentoyImageManager(_loc), http);
        var drive = new UsbDriveInfo
        {
            DevicePath = "/dev/sdx",
            DriveLetterOrMount = "/dev/sdx",
            DataPartitionMountPoint = _folder.FullName,
            Name = "Not real",
            SizeBytes = 1,
            IsVentoyInstalled = true
        };
        return await catalog.DownloadAndInstallAsync(new CatalogDownloadRequest(drive, ["clonezilla-live-3.3"], "ISO", IsoInsertPosition.Bottom, VerifySha256: true, DryRun: false));
    }
}
