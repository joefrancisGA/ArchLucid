using ArchLucid.Application.InfraEvidence;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.Scoping;

using FluentAssertions;

using static ArchLucid.Application.Tests.InfraEvidence.AttackerSecurityStatePathFeasibilityValidatorTests;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class AttackerSecurityStateBoundedReachabilityExecutionMemoryCacheTests
{
    private static readonly Guid TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid WorkspaceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid ProjectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
    private static readonly Guid PathId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
    private static readonly Guid SnapshotId = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee");
    private static readonly ProjectScopeKey Scope = ProjectScopeKey.Create(TenantId, WorkspaceId, ProjectId);

    [Fact]
    public void Search_reuses_prior_execution_across_separate_incremental_context_instances()
    {
        AttackerSecurityStateTraceResponse trace = SymbolicTraceBuilder.Build(
            initialPrincipal: "role-a",
            transitions:
            [
                SymbolicTraceBuilder.Transition("enter", "start", "station", "role-a", "role-a"),
                SymbolicTraceBuilder.Transition("finish", "station", "done", "role-a", "role-a"),
            ]);
        trace.SnapshotId = SnapshotId;
        trace.PathId = PathId;
        AttackerSecurityStateBoundedReachabilityExecutionMemoryCache cache = new();
        AttackerSecurityStateBoundedReachabilityIncrementalContext firstContext = new(cache);
        AttackerSecurityStateBoundedReachabilityIncrementalContext secondContext = new(cache);

        AttackerSecurityStateBoundedReachabilityResponse initial =
            AttackerSecurityStateBoundedReachabilitySearcher.Search(
                trace,
                goalNodeId: "done",
                maxExpansions: 8,
                incrementalContext: firstContext,
                scopeKey: Scope);

        initial.PriorExecutionReused.Should().BeFalse();
        initial.SearchComplete.Should().BeTrue();

        AttackerSecurityStateBoundedReachabilityResponse reused =
            AttackerSecurityStateBoundedReachabilitySearcher.Search(
                trace,
                goalNodeId: "done",
                maxExpansions: 8,
                incrementalContext: secondContext,
                scopeKey: Scope);

        reused.PriorExecutionReused.Should().BeTrue();
        reused.ExpandedStateCount.Should().Be(initial.ExpandedStateCount);
    }
}