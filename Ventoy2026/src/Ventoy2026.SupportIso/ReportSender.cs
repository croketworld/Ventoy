using System.Net.Http.Json;
using System.Text.Json;

namespace Ventoy2026.SupportIso;

/// <summary>Sends the reports to the support service.</summary>
/// <param name="http">Connection.</param>
internal sealed class ReportSender(HttpClient http)
{
    /// <summary>Address that receives the reports.</summary>
    public static readonly Uri Endpoint = new("https://support.croket.tech/api/v1/reports");

    /// <summary>Sends a report once.</summary>
    /// <param name="report">The report.</param>
    /// <param name="cancellationToken">Stops the sending.</param>
    /// <returns>What the service answered.</returns>
    public async Task<SendResult> SendAsync(SupportReport report, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await http.PostAsJsonAsync(Endpoint, report, SupportJsonContext.Default.SupportReport, cancellationToken).ConfigureAwait(false);
            var status = (int)response.StatusCode;
            if (!response.IsSuccessStatusCode)
            {
                return new SendResult(SendOutcome.Rejected, Status: status);
            }

            var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            return new SendResult(SendOutcome.Accepted, ReadCode(body), status);
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            return new SendResult(SendOutcome.Unreachable);
        }
    }

    private static string? ReadCode(string body)
    {
        try
        {
            using var document = JsonDocument.Parse(body);
            return document.RootElement.ValueKind == JsonValueKind.Object
                && document.RootElement.TryGetProperty("reportCode", out var code)
                && code.ValueKind == JsonValueKind.String
                    ? code.GetString()
                    : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
