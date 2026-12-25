using System.Globalization;
using System.Text.RegularExpressions;

namespace Ventoy2026.Core.Services.Installation;

/// <summary>Why the installer for Windows failed, as told by its log. The log is only compared with known texts.</summary>
/// <param name="Reason">Key of the text with the reason, or null if it is not known.</param>
/// <param name="ErrorCode">Error code of Windows.</param>
/// <param name="Detail">Error in the words of the installer, already cleaned.</param>
/// <param name="MayHaveChangedDrive">Whether it may have deleted the partitions.</param>
internal sealed partial record InstallerFailure(string? Reason, int? ErrorCode, string? Detail, bool MayHaveChangedDrive)
{
    /// <summary>Error code of Windows for a refused write.</summary>
    public const int AccessDenied = 5;

    private const string ErrorMark = "[ERROR]";

    /// <summary>Looks for the reason.</summary>
    /// <param name="log">What this run wrote in the log, or null if it cannot be read.</param>
    /// <returns>The failure.</returns>
    public static InstallerFailure Read(string? log)
    {
        // Without a log, nobody can say that the drive is as it was.
        var mayHaveChanged = string.IsNullOrWhiteSpace(log) || ChangesDrive().IsMatch(log);
        log ??= string.Empty;
        if (WriteError().Match(log) is { Success: true } match
            && int.TryParse(match.Groups["code"].ValueSpan, NumberStyles.None, CultureInfo.InvariantCulture, out var code))
        {
            return new InstallerFailure(GetReason(code), code, Detail: null, mayHaveChanged);
        }

        if (CannotOpen().IsMatch(log))
        {
            return new InstallerFailure("failure.in_use", ErrorCode: null, Detail: null, mayHaveChanged);
        }

        var line = log.Split('\n').LastOrDefault(IsError);
        var detail = line is null ? null : PlainText.Clean(line[(line.IndexOf(ErrorMark, StringComparison.Ordinal) + ErrorMark.Length)..]);
        return new InstallerFailure(Reason: null, ErrorCode: null, string.IsNullOrEmpty(detail) ? null : detail, mayHaveChanged);
    }

    private static bool IsError(string line) =>
        line.Contains(ErrorMark, StringComparison.Ordinal) && !line.Contains("####", StringComparison.Ordinal);

    private static string GetReason(int code) => code switch
    {
        AccessDenied => "failure.denied",
        19 => "failure.write_protected",
        32 or 33 => "failure.in_use",
        21 or 55 or 433 or 1167 => "failure.unplugged",
        _ => "failure.write_error"
    };

    [GeneratedRegex(@"(?:WriteFile error [^\n]*?ErrCode:|Failed to write \d+ \d+ |Write [^\n]*?ret:0 [^\n]*?Error:)(?<code>\d{1,9})\b", RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture)]
    private static partial Regex WriteError();

    [GeneratedRegex(@"Failed to (?:open physical disk|GetPhysicalHandle)", RegexOptions.CultureInvariant)]
    private static partial Regex CannotOpen();

    [GeneratedRegex(@"deleting all partitions|clean ?disk|delete partition|clean disk GPT|Formatting Part|Write Ventoy to disk|Change GPT partition", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex ChangesDrive();
}
