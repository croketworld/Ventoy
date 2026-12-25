namespace Ventoy2026.Core.Models;

public sealed record OperationProgress
{
    public int Percentage { get; init; }
    public string Stage { get; init; } = string.Empty;
    public string? Detail { get; init; }
    public bool IsCompleted { get; init; }
    public bool IsError { get; init; }

    public OperationProgress() { }

    public OperationProgress(
        int percentage,
        string stage,
        string? detail = null,
        bool isCompleted = false,
        bool isError = false)
    {
        Percentage = percentage;
        Stage = stage;
        Detail = detail;
        IsCompleted = isCompleted;
        IsError = isError;
    }
}

public sealed record OperationResult
{
    public bool Success { get; init; }
    public string Message { get; init; } = string.Empty;
    public string? CommandExecuted { get; init; }
    public int ExitCode { get; init; }

    /// <summary>Random password created by this operation. It is only reported here, once.</summary>
    public string? GeneratedPassword { get; init; }

    public OperationResult() { }

    public OperationResult(
        bool success,
        string message,
        string? commandExecuted = null,
        int exitCode = 0)
    {
        Success = success;
        Message = message;
        CommandExecuted = commandExecuted;
        ExitCode = exitCode;
    }

    public static OperationResult Ok(string message = "OK", string? commandExecuted = null) =>
        new(true, message, commandExecuted, 0);

    public static OperationResult Fail(string message, int exitCode = 1, string? commandExecuted = null) =>
        new(false, message, commandExecuted, exitCode == 0 ? 1 : exitCode);
}
