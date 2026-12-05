using ArchLucid.Application.InfraEvidence.Temporal;
using ArchLucid.Contracts.Findings;
using ArchLucid.Application.Governance;
using ArchLucid.Persistence.Models;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

using Moq;

using static ArchLucid.Application.InfraEvidence.Temporal.TemporalEvidence;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class TemporalPathConclusionReviewTests
{
    private static readonly ProjectSnapshotScopeKey Scope = ProjectSnapshotScopeKey.Create(
        ProjectScopeKey.Create(Key(1), Key(2), Key(3)), Key(4));
    private static readonly Guid PathId = Key(5);
    private static readonly DateTimeOffset Epoch = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly Requirement Hop = new(Key(6), "retained-hop");
    private static readonly Requirement Control = new(Key(7), "inherited-control");

    [Fact]
    public async Task Actual_retained_path_and_authorized_evidence_can_mark_an_incompatible_conclusion()
    {
        var fixture = new Fixture();
        var finding = new Finding { FindingId = "retained-path" };
        var outcome = await fixture.Review.AssessAndMarkAsync(Scope, PathId, finding, (_, _, _) =>
            Task.FromResult<TemporalPathConclusionReview.AuthorizedInputs?>(Inputs(fixture, overlap: false)));
        Assert.Equal(Outcome.Incompatible, outcome.Status);
        Assert.Equal("incompatible", finding.Properties[TemporalConclusionGate.HoldProperty]);

        var later = await fixture.Review.AssessAndMarkAsync(Scope, PathId, finding, (_, _, _) =>
            Task.FromResult<TemporalPathConclusionReview.AuthorizedInputs?>(Inputs(fixture, overlap: true)));
        Assert.Equal(Outcome.Coherent, later.Status);
        Assert.Equal("incompatible", finding.Properties[TemporalConclusionGate.HoldProperty]);
    }

    [Fact]
    public async Task Never_coexisted_timeline_holds_the_actual_shared_commit_and_finalization_validator()
    {
        // Independent FND-135 never-coexisted fixture: [0,4) and [4,9) touch but never overlap.
        var fixture = new Fixture();
        var finding = new Finding { FindingId = "never-coexisted", Severity = FindingSeverity.Critical };
        var inputs = Inputs(fixture, overlap: false);
        var hop = new TemporalPathEvidence.Assertion(Hop, fixture.Hop.EvidenceReference);
        TemporalPathEvidence.Assertion control = inputs.Manifest.AdditionalRequirements.Single();

        // Construct the timeline explicitly so this test doesn't depend on Inputs(...) internals.
        var exact = inputs with { Observations = [Observe(hop, 0, 4), Observe(control, 4, 9)] };
        var result = await fixture.Review.AssessAndMarkAsync(Scope, PathId, finding,
            (_, _, _) => Task.FromResult<TemporalPathConclusionReview.AuthorizedInputs?>(exact));

        Assert.Equal(Outcome.Incompatible, result.Status);
        Assert.Contains("incompatible evidence times",
            Assert.Single(FindingEvidenceReferentialIntegrityValidator.GetBlockingReasons(new RunRecord(), [finding])));
        var independent = new Finding { FindingId = "unaffected", Severity = FindingSeverity.Critical };
        Assert.Empty(FindingEvidenceReferentialIntegrityValidator.GetBlockingReasons(new RunRecord(), [independent]));
    }

    [Fact]
    public async Task Retained_snapshot_alone_cannot_support_a_temporal_conclusion()
    {
        var fixture = new Fixture();
        var finding = new Finding { FindingId = "retained-path" };
        var result = await fixture.Review.AssessAndMarkAsync(Scope, PathId, finding,
            (scope, path, _) =>
            {
                Assert.Equal(Scope, scope);
                Assert.Equal(PathId, path);
                return Task.FromResult<TemporalPathConclusionReview.AuthorizedInputs?>(null);
            });
        Assert.Equal(Outcome.Unknown, result.Status);
        Assert.Equal("authorized-temporal-evidence-unavailable", result.Reason);
        Assert.Equal("unknown", finding.Properties[TemporalConclusionGate.HoldProperty]);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Foreign_or_revoked_scope_cannot_request_temporal_evidence(bool beforeRead)
    {
        var fixture = new Fixture();
        if (beforeRead)
            fixture.Active = new();
        else
            fixture.Repository.Setup(p => p.ListHopsByPathInScopeAsync(Scope.Project, PathId, default))
                .ReturnsAsync(() => { fixture.Active = new(); return [fixture.Hop]; });
        var result = await fixture.Review.AssessAndMarkAsync(Scope, PathId, new Finding { FindingId = "held" },
            (_, _, _) => throw new InvalidOperationException("Invalid scope must not request evidence."));
        Assert.Equal(Outcome.Unknown, result.Status);
        if (beforeRead)
            fixture.Repository.VerifyNoOtherCalls();
    }

    private sealed class Fixture
    {
        internal ScopeContext Active = new() { TenantId = Scope.TenantId, WorkspaceId = Scope.WorkspaceId, ProjectId = Scope.ProjectId };
        internal Mock<ISecurityEvidencePathRepository> Repository { get; } = new(MockBehavior.Strict);
        internal SecurityEvidencePathHopRecord Hop { get; } = new()
        {
            HopRowId = Key(20), PathId = PathId, TenantId = Scope.TenantId, HopOrdinal = 1,
            CloudResourceId = Key(6), EvidenceReference = "snapshot-bound-hop", HopConfidenceBand = PathConfidenceBand.HighlyLikely,
        };

        internal TemporalPathConclusionReview Review { get; }

        internal Fixture()
        {
            Repository.Setup(p => p.TryGetByIdInScopeAsync(Scope.Project, PathId, default))
                .ReturnsAsync(new SecurityEvidencePathRecord
                {
                    PathId = PathId, SnapshotId = Scope.SnapshotId, TenantId = Scope.TenantId, WorkspaceId = Scope.WorkspaceId,
                    ProjectId = Scope.ProjectId, PathKind = PathKind.IntendedReachability, PathConfidenceBand = PathConfidenceBand.HighlyLikely,
                });
            Repository.Setup(p => p.ListHopsByPathInScopeAsync(Scope.Project, PathId, default)).ReturnsAsync([Hop]);
            var active = new Mock<IScopeContextProvider>();
            active.Setup(p => p.GetCurrentScope()).Returns(() => Active);
            Review = new(Repository.Object, active.Object);
        }
    }

    private static TemporalPathConclusionReview.AuthorizedInputs Inputs(Fixture fixture, bool overlap)
    {
        var hop = new TemporalPathEvidence.Assertion(Hop, fixture.Hop.EvidenceReference);
        var control = new TemporalPathEvidence.Assertion(Control, "control-receipt");
        return new(new(Scope, PathId, Complete: true, [new(fixture.Hop.HopRowId, hop)], [control]),
            [Observe(hop, 0, 4), Observe(control, overlap ? 2 : 4, 8)]);
    }

    private static Observation Observe(TemporalPathEvidence.Assertion assertion, int from, int until) =>
        new(Scope, assertion.Requirement, assertion.EvidenceId, Epoch, Epoch.AddMinutes(9), Epoch.AddMinutes(from + 1),
            Epoch.AddMinutes(10), Epoch.AddMinutes(from), Epoch.AddMinutes(until), TimeSpan.Zero, "version-1", true);

    private static Guid Key(int index) => new(index, 0, 0, new byte[8]);
}
