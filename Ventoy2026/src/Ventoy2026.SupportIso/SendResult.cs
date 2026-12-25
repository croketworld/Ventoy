namespace Ventoy2026.SupportIso;

/// <summary>Answer of the support service.</summary>
/// <param name="Outcome">How it ended.</param>
/// <param name="ReportCode">Number that the service gave. It is never made up here.</param>
/// <param name="Status">HTTP status, or 0 without an answer.</param>
internal sealed record SendResult(SendOutcome Outcome, string? ReportCode = null, int Status = 0);
