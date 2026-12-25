using Ventoy2026.Core.Models;

namespace Ventoy2026.Tests.Installation;

/// <summary>Keeps the progress in order.</summary>
internal sealed class ListProgress : IProgress<OperationProgress>
{
    public List<OperationProgress> Reports { get; } = [];

    public void Report(OperationProgress value) => Reports.Add(value);
}
