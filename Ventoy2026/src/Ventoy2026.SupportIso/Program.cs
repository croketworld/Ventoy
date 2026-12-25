using System.Text;

namespace Ventoy2026.SupportIso;

/// <summary>Support screen of the F8 key. It starts alone from /ventoy/croket-support.iso.</summary>
internal static class Program
{
    /// <summary>Gets a value indicating whether the report is sent from here. The service does not accept reports without an identity yet.</summary>
    private static bool SendsReports => false;

    /// <summary>Shows the support screen.</summary>
    /// <returns>Always 0: the computer restarts afterwards.</returns>
    public static async Task<int> Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.InputEncoding = Encoding.UTF8;

        var reader = new MachineReader("/");
        var parameters = reader.ReadParameters();
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("Ventoy-Support/0.0.1");

        var screen = new SupportScreen(Console.In, Console.Out, new SupportTexts(parameters.IsSpanish), SendsReports ? new ReportSender(http) : null);
        await screen.RunAsync(parameters.VentoyVersion, reader.Read()).ConfigureAwait(false);
        return 0;
    }
}
