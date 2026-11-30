using ArchLucid.ContextIngestion.Delta;
using ArchLucid.ContextIngestion.Models;

namespace ArchLucid.ContextIngestion.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class ConnectorDeltaCancellationTests
{
    [Fact]
    public async Task Pre_canceled_delta_does_not_enter_the_computer()
    {
        RecordingComputer computer = new();
        CancellationToken cancellationToken = new(canceled: true);

        OperationCanceledException error = await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            ConnectorDeltaAsyncHelper.ComputeAsync(
                new NormalizedContextBatch(), null, "Document", item => item.ObjectId, computer, cancellationToken));

        Assert.Equal(cancellationToken, error.CancellationToken);
        Assert.Equal(0, computer.Calls);
    }

    [Fact]
    public async Task Cancellation_during_synchronous_delta_calculation_does_not_publish_a_result()
    {
        using CancellationTokenSource source = new();
        RecordingComputer computer = new(source.Cancel);

        OperationCanceledException error = await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            ConnectorDeltaAsyncHelper.ComputeAsync(
                new NormalizedContextBatch(), null, "Document", item => item.ObjectId, computer, source.Token));

        Assert.Equal(source.Token, error.CancellationToken);
        Assert.Equal(1, computer.Calls);
    }

    private sealed class RecordingComputer(Action? onCompute = null) : IConnectorDeltaComputer
    {
        internal int Calls { get; private set; }

        public ContextDelta Compute(
            IReadOnlyList<CanonicalObject> current,
            IReadOnlyList<CanonicalObject> previous,
            Func<CanonicalObject, string> stableKeySelector)
        {
            Calls++;
            onCompute?.Invoke();
            return new ContextDelta();
        }
    }
}
