using ArchLucid.Core.Analysis;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Orchestration.AnalysisRecovery;

namespace ArchLucid.Persistence.Tests.Orchestration;

[Trait("Category", "Unit")]
[Trait("Suite", "Persistence")]
public sealed class NoOpCoverageEngineeringRepositoryTests
{
    private static readonly ProjectScopeKey Scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
    private static readonly DateTime ObservedUtc = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task All_operations_honor_cancellation()
    {
        NoOpCoverageEngineeringRepository repository = new();
        CancellationToken canceled = new(canceled: true);
        Guid id = Guid.NewGuid();

        Func<Task>[] operations =
        [
            () => repository.ObserveAsync(Scope, Signal(id), canceled),
            () => repository.GetMetricsAsync(Scope, canceled),
            () => repository.ListCasesAsync(Scope, canceled),
            () => repository.ListImpactsAsync(Scope, id, canceled),
            () => repository.FindOpenContradictionCaseIdAsync(Scope, "subject", "product", id, id, canceled),
            () => repository.ReviewAsync(Scope, id, "reviewer", Review(), ObservedUtc, canceled),
        ];

        foreach (Func<Task> operation in operations)
        {
            OperationCanceledException exception = await Assert.ThrowsAnyAsync<OperationCanceledException>(operation);
            Assert.Equal(canceled, exception.CancellationToken);
        }
    }

    [Fact]
    public async Task Uncanceled_operations_still_return_no_storage_defaults()
    {
        NoOpCoverageEngineeringRepository repository = new();
        Guid id = Guid.NewGuid();
        CancellationToken ct = CancellationToken.None;

        await repository.ObserveAsync(Scope, Signal(id), ct);
        Assert.Equal(new CoverageEngineeringMetrics(0, 0, 0, 0), await repository.GetMetricsAsync(Scope, ct));
        Assert.Empty(await repository.ListCasesAsync(Scope, ct));
        Assert.Empty(await repository.ListImpactsAsync(Scope, id, ct));
        Assert.Null(await repository.FindOpenContradictionCaseIdAsync(Scope, "subject", "product", id, id, ct));
        Assert.False(await repository.ReviewAsync(Scope, id, "reviewer", Review(), ObservedUtc, ct));
    }

    private static CoverageEngineeringSignal Signal(Guid id) =>
        new("subject", "product", "type", "dimension", null, "observation", null, "reason", id, id, ObservedUtc);

    private static CoverageEngineeringReview Review() => new(null, "review", null, null, null);
}
