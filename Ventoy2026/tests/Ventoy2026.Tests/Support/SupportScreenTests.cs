using System.Net;
using Ventoy2026.SupportIso;
using Ventoy2026.Tests.Installation;
using Xunit;

namespace Ventoy2026.Tests.Support;

public sealed class SupportScreenTests
{
    private static readonly MachineInfo Online = new("Maker", "Model", "UEFI", 8192, HasNetwork: true);

    [Fact]
    public async Task WithoutNetwork_ShowsTheReportAndSaysThatItIsNotSaved()
    {
        var (screen, sent) = await RunAsync("9\n2\nNo arranca\nyo@example.com\n\n", Online with { HasNetwork = false });

        Assert.Equal(0, sent);
        Assert.Contains("Secure Boot o UEFI", screen, StringComparison.Ordinal);
        Assert.Contains("No arranca", screen, StringComparison.Ordinal);
        Assert.Contains("Email: yo@example.com", screen, StringComparison.Ordinal);
        Assert.Contains("ni se guarda", screen, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("s", 1)]
    [InlineData("S", 1)]
    [InlineData("n", 0)]
    [InlineData("", 0)]
    public async Task OnlySendsWhenTheUserSaysSo(string answer, int expected)
    {
        var (_, sent) = await RunAsync($"1\nNo arranca\n\n{answer}\n\n", Online);

        Assert.Equal(expected, sent);
    }

    [Fact]
    public async Task WhenTheServiceRefuses_TheReportStaysOnTheScreen()
    {
        var (screen, _) = await RunAsync("1\nNo arranca\n\ns\n\n", Online, HttpStatusCode.Unauthorized);

        Assert.Contains("error 401", screen, StringComparison.Ordinal);
        Assert.Contains("ni se guarda", screen, StringComparison.Ordinal);
    }

    [Fact]
    public async Task WithoutSender_OnlyShowsWhereToWriteIt()
    {
        using var input = new StringReader("1\nNo arranca\n\n");
        using var output = new StringWriter();

        await new SupportScreen(input, output, new SupportTexts(spanish: true), sender: null).RunAsync("1.1.19", Online);

        var screen = output.ToString();
        Assert.Contains("Ventoy 1.1.19 - Una imagen no arranca", screen, StringComparison.Ordinal);
        Assert.Contains("https://support.croket.tech", screen, StringComparison.Ordinal);
        Assert.DoesNotContain("Correo", screen, StringComparison.Ordinal);
        Assert.DoesNotContain("Enviar", screen, StringComparison.Ordinal);
    }

    [Fact]
    public async Task WithoutKeyboard_Ends()
    {
        var (screen, sent) = await RunAsync(string.Empty, Online);

        Assert.Equal(0, sent);
        Assert.Contains("ni se guarda", screen, StringComparison.Ordinal);
    }

    private static async Task<(string Screen, int Sent)> RunAsync(string keys, MachineInfo machine, HttpStatusCode status = HttpStatusCode.Created)
    {
        var sent = 0;
        using var handler = new AnswerHandler(() =>
        {
            sent++;
            return new HttpResponseMessage(status) { Content = new StringContent("""{"reportCode":"RPT-1"}""") };
        });
        using var http = new HttpClient(handler);
        using var input = new StringReader(keys);
        using var output = new StringWriter();
        await new SupportScreen(input, output, new SupportTexts(spanish: true), new ReportSender(http)).RunAsync("1.1.19", machine);
        return (output.ToString(), sent);
    }
}
