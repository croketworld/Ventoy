namespace Ventoy2026.Cli.Ui;

/// <summary>Reports in order and at once. <see cref="Progress{T}"/> can report after the final result in a console.</summary>
/// <typeparam name="T">What is reported.</typeparam>
/// <param name="report">Receives each report.</param>
public sealed class ImmediateProgress<T>(Action<T> report) : IProgress<T>
{
    /// <inheritdoc />
    public void Report(T value) => report(value);
}
