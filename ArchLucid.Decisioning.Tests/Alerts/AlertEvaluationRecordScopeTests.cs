using ArchLucid.Contracts.Advisory.Workflow;
using ArchLucid.Decisioning.Alerts;

using FluentAssertions;

namespace ArchLucid.Decisioning.Tests.Alerts;

[Trait("Category", "Unit")]
public sealed class AlertEvaluationRecordScopeTests
{
    private static readonly Guid TenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid WorkspaceId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid ProjectId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly Guid RunId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

    [Fact]
    public void ForRun_WhenRunIdNull_ReturnsEmptySequence()
    {
        RecommendationRecord foreign = CreateRecord(RunId, TenantId, WorkspaceId, ProjectId);
        AlertEvaluationContext context = new()
        {
            TenantId = TenantId,
            WorkspaceId = WorkspaceId,
            ProjectId = ProjectId,
            RunId = null,
            RecommendationRecords = [foreign]
        };

        IEnumerable<RecommendationRecord> scoped = AlertEvaluationRecordScope.ForRun(context);

        scoped.Should().BeEmpty();
    }

    [Fact]
    public void ForRun_FiltersByRunIdAndScopeTriple()
    {
        Guid otherRun = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        Guid otherTenant = Guid.Parse("44444444-4444-4444-4444-444444444444");

        RecommendationRecord matching = CreateRecord(RunId, TenantId, WorkspaceId, ProjectId);
        RecommendationRecord wrongRun = CreateRecord(otherRun, TenantId, WorkspaceId, ProjectId);
        RecommendationRecord wrongTenant = CreateRecord(RunId, otherTenant, WorkspaceId, ProjectId);

        AlertEvaluationContext context = new()
        {
            TenantId = TenantId,
            WorkspaceId = WorkspaceId,
            ProjectId = ProjectId,
            RunId = RunId,
            RecommendationRecords = [matching, wrongRun, wrongTenant]
        };

        IEnumerable<RecommendationRecord> scoped = AlertEvaluationRecordScope.ForRun(context);

        scoped.Should().ContainSingle().Which.Should().BeSameAs(matching);
    }

    private static RecommendationRecord CreateRecord(
        Guid runId,
        Guid tenantId,
        Guid workspaceId,
        Guid projectId) =>
        new()
        {
            RecommendationId = Guid.NewGuid(),
            TenantId = tenantId,
            WorkspaceId = workspaceId,
            ProjectId = projectId,
            RunId = runId,
            Title = "title"
        };
}