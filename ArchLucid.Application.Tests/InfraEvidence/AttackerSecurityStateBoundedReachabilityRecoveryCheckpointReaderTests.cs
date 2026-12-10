using ArchLucid.Application.InfraEvidence;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Orchestration.AnalysisRecovery;

using FluentAssertions;

using Moq;

using static ArchLucid.Application.Tests.InfraEvidence.AttackerSecurityStatePathFeasibilityValidatorTests;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class AttackerSecurityStateBoundedReachabilityRecoveryCheckpointReaderTests
{
    private static readonly Guid TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid WorkspaceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid ProjectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
    private static readonly Guid PathId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
    private static readonly Guid SnapshotId = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee");
    private static readonly ProjectScopeKey Scope = ProjectScopeKey.Create(TenantId, WorkspaceId, ProjectId);

    [Fact]
    public async Task Search_reuses_analysis_recovery_checkpoint_inside_active_fence()
    {
        ScopeContext scopeContext = new()
        {
            TenantId = TenantId,
            WorkspaceId = WorkspaceId,
            ProjectId = ProjectId,
        };
        Mock<IScopeContextProvider> scopes = new();
        scopes.Setup(provider => provider.GetCurrentScope()).Returns(scopeContext);

        InMemoryAnalysisRecoveryRepository checkpoints = new(scopes.Object);
        AttackerSecurityStateTraceResponse trace = SymbolicTraceBuilder.Build(
            initialPrincipal: "role-a",
            transitions:
            [
                SymbolicTraceBuilder.Transition("enter", "start", "station", "role-a", "role-a"),
                SymbolicTraceBuilder.Transition("finish", "station", "done", "role-a", "role-a"),
            ]);
        trace.SnapshotId = SnapshotId;
        trace.PathId = PathId;

        string digest = AttackerSecurityStateBoundedReachabilityExecutionDigest.Build(trace, "done", maxExpansions: 8);
        AttackerSecurityStateBoundedReachabilityResponse stored = AttackerSecurityStateBoundedReachabilitySearcher.Search(
            trace,
            goalNodeId: "done",
            maxExpansions: 8);
        stored.ExpandedStateCount.Should().BeGreaterThan(0);

        AnalysisRecoveryStageKey stageKey = new(
            Scope,
            AttackerSecurityStateBoundedReachabilityRecoveryStages.Pipeline,
            SnapshotId,
            AttackerSecurityStateBoundedReachabilityRecoveryStages.BoundedReachability(PathId));

        AnalysisRecoveryClaim claimed = await checkpoints.ClaimAsync(
            stageKey,
            digest,
            Guid.NewGuid(),
            leaseSeconds: 60,
            maxAttempts: 3,
            CancellationToken.None);

        string checkpointJson = AttackerSecurityStateBoundedReachabilityCheckpointCodec.Serialize(stored);

        await checkpoints.CompleteAsync(
            stageKey,
            claimed.Owner!.Value,
            claimed.Fence,
            checkpointJson,
            unitOfWork: null,
            CancellationToken.None);

        AttackerSecurityStateBoundedReachabilityExecutionMemoryCache processMemory =
            new();

        AttackerSecurityStateBoundedReachabilityRecoveryCheckpointReader recoveryReader =
            new(checkpoints);

        AttackerSecurityStateBoundedReachabilityExecutionCache cache = new(processMemory, recoveryReader);

        using (AnalysisRecoveryFenceContext.Enter(stageKey, claimed.Owner!.Value, claimed.Fence, observationUtc: null))
        {
            AttackerSecurityStateBoundedReachabilityIncrementalContext incrementalContext = new(cache);

            AttackerSecurityStateBoundedReachabilityResponse reused =
                AttackerSecurityStateBoundedReachabilitySearcher.Search(
                    trace,
                    goalNodeId: "done",
                    maxExpansions: 8,
                    incrementalContext,
                    scopeKey: Scope);

            reused.PriorExecutionReused.Should().BeTrue();
            reused.ExpandedStateCount.Should().Be(stored.ExpandedStateCount);
        }
    }
}