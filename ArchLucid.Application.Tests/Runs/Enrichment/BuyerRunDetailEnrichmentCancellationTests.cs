using ArchLucid.Application.Runs.Enrichment;
using ArchLucid.Persistence.Queries;

namespace ArchLucid.Application.Tests.Runs.Enrichment;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class BuyerRunDetailEnrichmentCancellationTests
{
    [Fact]
    public async Task Pre_canceled_caller_does_not_start_optional_enrichment()
    {
        using CancellationTokenSource caller = new();
        await caller.CancelAsync();
        int invocations = 0;
        TestSlice optional = new(_ =>
        {
            invocations++;
            return Task.CompletedTask;
        });

        OperationCanceledException ex = await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => AuthorityRunDetailEnrichmentComposer.InvokeFailSoftAsync(BuyerContext(), optional, caller.Token));

        Assert.Equal(caller.Token, ex.CancellationToken);
        Assert.Equal(0, invocations);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Cancellation_during_enrichment_stops_the_caller_even_when_the_dependency_returns(bool dependencyThrows)
    {
        using CancellationTokenSource caller = new();
        TestSlice optional = new(token =>
        {
            caller.Cancel();
            return dependencyThrows ? Task.FromCanceled(token) : Task.CompletedTask;
        });

        OperationCanceledException ex = await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => AuthorityRunDetailEnrichmentComposer.InvokeFailSoftAsync(BuyerContext(), optional, caller.Token));

        Assert.Equal(caller.Token, ex.CancellationToken);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Optional_dependency_failure_remains_fail_soft_for_an_active_caller(bool dependencyCanceled)
    {
        TestSlice optional = new(_ => Task.FromException(dependencyCanceled
            ? new OperationCanceledException("Optional dependency canceled.")
            : new InvalidOperationException("Optional dependency unavailable.")));

        await AuthorityRunDetailEnrichmentComposer.InvokeFailSoftAsync(BuyerContext(), optional, CancellationToken.None);
    }

    private static RunDetailEnrichmentContext BuyerContext() =>
        new() { Detail = new RunDetailDto(), FailSoft = true };

    private sealed class TestSlice(Func<CancellationToken, Task> run) : IRunDetailEnrichmentSlice
    {
        public Task EnrichAsync(RunDetailEnrichmentContext context, CancellationToken cancellationToken) =>
            run(cancellationToken);
    }
}
