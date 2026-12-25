using System.Globalization;

namespace Ventoy2026.SupportIso;

/// <summary>Asks what happened and shows the report or, if there is a sender and the user says so, sends it.</summary>
/// <param name="input">Keyboard.</param>
/// <param name="output">Screen.</param>
/// <param name="texts">Texts.</param>
/// <param name="sender">Sends the report. Without it, the report is only shown.</param>
internal sealed class SupportScreen(TextReader input, TextWriter output, SupportTexts texts, ReportSender? sender)
{
    /// <summary>Shows the screen until the user ends.</summary>
    /// <param name="version">Version of Ventoy, or null.</param>
    /// <param name="machine">The computer.</param>
    /// <returns>A task.</returns>
    public async Task RunAsync(string? version, MachineInfo machine)
    {
        ArgumentNullException.ThrowIfNull(machine);
        Write($"Ventoy by CroketWorld - {texts.Title}");
        Write($"{machine.Vendor} {machine.Product} | {machine.Firmware} | {machine.MemoryMb} MB");
        Write(string.Empty);
        for (var i = 0; i < texts.Problems.Count; i++)
        {
            Write($"  {i + 1}. {texts.Problems[i]}");
        }

        var title = AskProblem();
        var description = Ask(texts.AskDescription);
        var contact = sender is null ? null : Ask(texts.AskContact);
        var report = SupportReport.Create(version, title, description, contact, machine);

        Write(string.Empty);
        if (!await TrySendAsync(report, machine.HasNetwork).ConfigureAwait(false))
        {
            Write(string.Empty);
            Write($"{report.ApplicationName} {report.ApplicationVersion} - {report.Title}");
            Write(report.UserComment);
            Write(string.Empty);
            Write(texts.NotSent);
        }

        Write(string.Empty);
        Ask(texts.Restart);
    }

    private async Task<bool> TrySendAsync(SupportReport report, bool hasNetwork)
    {
        if (sender is null)
        {
            return false;
        }

        if (!hasNetwork)
        {
            Write(texts.NoNetwork);
            return false;
        }

        Write(texts.Notice);
        if (!string.Equals(Ask(texts.AskSend), texts.Yes, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        Write(texts.Sending);
        var result = await sender.SendAsync(report).ConfigureAwait(false);
        Write(texts.Describe(result));
        return result.Outcome == SendOutcome.Accepted;
    }

    private string AskProblem()
    {
        while (true)
        {
            var answer = Ask($"{texts.AskProblem} [1]");
            if (string.IsNullOrEmpty(answer))
            {
                return texts.Problems[0];
            }

            if (int.TryParse(answer, NumberStyles.None, CultureInfo.InvariantCulture, out var number) && number >= 1 && number <= texts.Problems.Count)
            {
                return texts.Problems[number - 1];
            }
        }
    }

    private string? Ask(string question)
    {
        output.Write($"{question}: ");
        return input.ReadLine()?.Trim();
    }

    private void Write(string line) => output.WriteLine(line);
}
