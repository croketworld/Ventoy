namespace Ventoy2026.Core.Services.Installation;

/// <summary>How a program ended.</summary>
/// <param name="ExitCode">Its exit code.</param>
/// <param name="Output">What it wrote.</param>
/// <param name="Error">What it wrote as errors.</param>
/// <param name="StartError">Error code of the system if it could not start.</param>
public sealed record ProcessOutcome(int ExitCode, string Output, string Error, int? StartError = null);
