using System.ComponentModel;
using System.Diagnostics;
using System.Text;

namespace Ventoy2026.Core.Services.Installation;

/// <summary>Runs real programs, without a window.</summary>
public sealed class ProcessRunner : IProcessRunner
{
    /// <inheritdoc />
    public async Task<ProcessOutcome> RunAsync(ProcessRequest request, Action<string>? onLine = null)
    {
        ArgumentNullException.ThrowIfNull(request);
        var start = new ProcessStartInfo(request.FileName, request.Arguments)
        {
            WorkingDirectory = request.WorkingDirectory ?? string.Empty,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };

        using var process = new Process { StartInfo = start };
        try
        {
            process.Start();
        }
        catch (Win32Exception exception)
        {
            return new ProcessOutcome(-1, string.Empty, exception.Message, exception.NativeErrorCode);
        }

        // The errors are read at the same time: a full pipe would stop the program.
        var errors = process.StandardError.ReadToEndAsync();
        await WriteInputAsync(process, request.Input).ConfigureAwait(false);
        var output = new StringBuilder();
        while (await process.StandardOutput.ReadLineAsync().ConfigureAwait(false) is { } line)
        {
            output.AppendLine(line);
            onLine?.Invoke(line);
        }

        await process.WaitForExitAsync().ConfigureAwait(false);
        return new ProcessOutcome(process.ExitCode, output.ToString(), await errors.ConfigureAwait(false));
    }

    private static async Task WriteInputAsync(Process process, string? input)
    {
        try
        {
            await process.StandardInput.WriteAsync(input).ConfigureAwait(false);
            process.StandardInput.Close();
        }
        catch (IOException)
        {
            // The program ended without reading. Its exit code tells what happened.
        }
    }
}
