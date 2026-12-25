using Ventoy2026.Core.Services.Installation;

namespace Ventoy2026.Tests.Installation;

/// <summary>Never runs anything. It keeps what would have been run.</summary>
internal sealed class FakeRunner(Func<ProcessRequest, ProcessOutcome> answer) : IProcessRunner
{
    public List<ProcessRequest> Requests { get; } = [];

    public Task<ProcessOutcome> RunAsync(ProcessRequest request, Action<string>? onLine = null)
    {
        Requests.Add(request);
        var outcome = answer(request);
        foreach (var line in outcome.Output.Split('\n'))
        {
            onLine?.Invoke(line);
        }

        return Task.FromResult(outcome);
    }
}
