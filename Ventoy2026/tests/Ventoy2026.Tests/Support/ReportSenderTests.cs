using System.Net;
using Ventoy2026.SupportIso;
using Ventoy2026.Tests.Installation;
using Xunit;

namespace Ventoy2026.Tests.Support;

public sealed class ReportSenderTests
{
    private static readonly SupportReport Report = new("Ventoy", "1.1.19", "Title", "Comment");

    [Fact]
    public async Task Accepted_GivesTheNumberOfTheService()
    {
        var result = await SendAsync(() => Answer(HttpStatusCode.Created, """{"ok":true,"reportCode":"RPT-20261225-ABC123"}"""));

        Assert.Equal(new SendResult(SendOutcome.Accepted, "RPT-20261225-ABC123", 201), result);
    }

    [Theory]
    [InlineData("")]
    [InlineData("[]")]
    [InlineData("""{"ok":true}""")]
    [InlineData("""{"reportCode":7}""")]
    public async Task AcceptedWithoutNumber_NeverMakesOneUp(string body)
    {
        var result = await SendAsync(() => Answer(HttpStatusCode.OK, body));

        Assert.Equal(SendOutcome.Accepted, result.Outcome);
        Assert.Null(result.ReportCode);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task Rejected_KeepsTheError(HttpStatusCode status)
    {
        var result = await SendAsync(() => Answer(status, "{}"));

        Assert.Equal(new SendResult(SendOutcome.Rejected, null, (int)status), result);
    }

    [Fact]
    public async Task WithoutNetwork_SaysThatThereIsNoAnswer()
    {
        var result = await SendAsync(() => throw new HttpRequestException("no network"));

        Assert.Equal(SendOutcome.Unreachable, result.Outcome);
    }

    private static HttpResponseMessage Answer(HttpStatusCode status, string body) => new(status) { Content = new StringContent(body) };

    private static async Task<SendResult> SendAsync(Func<HttpResponseMessage> answer)
    {
        using var handler = new AnswerHandler(answer);
        using var http = new HttpClient(handler);
        return await new ReportSender(http).SendAsync(Report);
    }
}
