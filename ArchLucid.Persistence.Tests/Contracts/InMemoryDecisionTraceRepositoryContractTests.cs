using ArchLucid.Contracts.Persistence.DecisionTraces;
using ArchLucid.Core.Scoping;
using ArchLucid.Decisioning.Interfaces;
using ArchLucid.Decisioning.Repositories;

namespace ArchLucid.Persistence.Tests.Contracts;

/// <summary>
///     Runs <see cref="DecisionTraceRepositoryContractTests" /> against <see cref="InMemoryDecisionTraceRepository" />.
/// </summary>
[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class InMemoryDecisionTraceRepositoryContractTests : DecisionTraceRepositoryContractTests
{
    [Fact]
    public async Task Save_rejects_a_duplicate_retained_trace_id_and_preserves_the_original()
    {
        var repository = new InMemoryDecisionTraceRepository();
        ScopeContext scope = new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        Guid traceId = Guid.NewGuid();
        Guid runId = Guid.NewGuid();
        CancellationToken ct = CancellationToken.None;

        await repository.SaveAsync(Trace("first note"), ct);
        await Assert.ThrowsAsync<InvalidOperationException>(() => repository.SaveAsync(Trace("second note"), ct));

        DecisionTraceDto? original = await repository.GetByIdAsync(scope, traceId, ct);
        Assert.Equal("first note", Assert.Single(Assert.IsType<RuleAuditTraceDto>(original).RuleAudit.Notes));

        DecisionTraceDto Trace(string note) => RuleAuditTraceDto.From(new RuleAuditTracePayload
        {
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
            RunId = runId,
            DecisionTraceId = traceId,
            CreatedUtc = new DateTime(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc),
            RuleSetId = "test-policy",
            RuleSetVersion = "1",
            RuleSetHash = "fixture",
            Notes = [note],
        });
    }

    protected override IDecisionTraceRepository CreateRepository()
    {
        return new InMemoryDecisionTraceRepository();
    }
}
