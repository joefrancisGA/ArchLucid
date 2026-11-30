using ArchLucid.Application.Findings;
using ArchLucid.Contracts.Analysis;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Analysis;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;

using Moq;

namespace ArchLucid.Application.Tests.Findings;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class Fnd116EvidenceConflictAdjudicationTests
{
    [Theory]
    [InlineData(FindingMergeConflictResolutionAction.AcceptAlternate)]
    [InlineData(FindingMergeConflictResolutionAction.KeepBoth)]
    public async Task Commands_that_do_not_select_available_evidence_cannot_clear_authority_hold(
        FindingMergeConflictResolutionAction action)
    {
        var fixture = new ConflictFixture();

        await Assert.ThrowsAsync<ConflictException>(() => fixture.Service.TryResolveAsync(
            fixture.Scope, fixture.Snapshot.RunId, "conflict-a", action));

        fixture.Snapshots.Verify(repository => repository.SaveAsync(
                It.IsAny<FindingsSnapshot>(), It.IsAny<CancellationToken>(),
                It.IsAny<System.Data.IDbConnection?>(), It.IsAny<System.Data.IDbTransaction?>()),
            Times.Never);
        Assert.True(AuthorityAnalysisCoverage.HasUnresolvedEvidenceConflict(fixture.Snapshot));
    }

    [Fact]
    public async Task Selecting_the_primary_clears_only_the_adjudicated_conflict()
    {
        var fixture = new ConflictFixture();

        Assert.Equal(FindingMergeConflictResolveResult.Resolved, await fixture.Service.TryResolveAsync(
            fixture.Scope, fixture.Snapshot.RunId, "conflict-a", FindingMergeConflictResolutionAction.AcceptPrimary));

        Assert.Contains(fixture.Snapshot.Findings, row => row.FindingId == "conflict-a" &&
            row.FindingType == "FindingMergeConflictResolved");
        Assert.Contains(fixture.Snapshot.Findings, row => row.FindingId == "conflict-b" &&
            row.FindingType == "FindingMergeConflict");
        Assert.Equal(ConflictFixture.OtherConflict, Assert.Single(fixture.Snapshot.EngineFailures).ErrorMessage);
        Assert.True(AuthorityAnalysisCoverage.HasUnresolvedEvidenceConflict(fixture.Snapshot));

        Assert.Equal(FindingMergeConflictResolveResult.Resolved, await fixture.Service.TryResolveAsync(
            fixture.Scope, fixture.Snapshot.RunId, "conflict-b", FindingMergeConflictResolutionAction.AcceptPrimary));

        Assert.False(AuthorityAnalysisCoverage.HasUnresolvedEvidenceConflict(fixture.Snapshot));
    }

    [Fact]
    public async Task Snapshot_associated_with_another_run_cannot_be_adjudicated()
    {
        var fixture = new ConflictFixture();
        Guid requestedRun = fixture.Snapshot.RunId;
        fixture.Snapshot.RunId = Guid.NewGuid();

        Assert.Equal(FindingMergeConflictResolveResult.NotFound, await fixture.Service.TryResolveAsync(
            fixture.Scope, requestedRun, "conflict-a", FindingMergeConflictResolutionAction.AcceptPrimary));

        fixture.Snapshots.Verify(repository => repository.SaveAsync(
                It.IsAny<FindingsSnapshot>(), It.IsAny<CancellationToken>(),
                It.IsAny<System.Data.IDbConnection?>(), It.IsAny<System.Data.IDbTransaction?>()),
            Times.Never);
    }

    [Fact]
    public async Task Resolving_finding_merges_does_not_adjudicate_the_immutable_storage_observations()
    {
        var fixture = new ConflictFixture();
        var evidence = new ResourceAnalysisCoverageDetail(
            1, "incomplete", Guid.NewGuid(), new Dictionary<string, int>(), 0,
            [new("/subscriptions/s/resourceGroups/g/providers/Microsoft.Storage/storageAccounts/a",
                "a", "Microsoft.Storage/storageAccounts", "AllowBlobPublicAccess", "partial",
                AuthorityAnalysisCoverage.EvidenceConflictReasonCode, null, null, null)]);
        fixture.Snapshot.ResourceCoverage = evidence;

        Assert.Equal(FindingMergeConflictResolveResult.NotFound, await fixture.Service.TryResolveAsync(
            fixture.Scope, fixture.Snapshot.RunId, "AllowBlobPublicAccess", FindingMergeConflictResolutionAction.AcceptPrimary));
        foreach (string merge in new[] { "conflict-a", "conflict-b" })
            Assert.Equal(FindingMergeConflictResolveResult.Resolved, await fixture.Service.TryResolveAsync(
                fixture.Scope, fixture.Snapshot.RunId, merge, FindingMergeConflictResolutionAction.AcceptPrimary));

        Assert.Empty(fixture.Snapshot.EngineFailures);
        Assert.Same(evidence, fixture.Snapshot.ResourceCoverage);
        Assert.True(AuthorityAnalysisCoverage.HasCommitBlockingFailures(fixture.Snapshot));
        AnalysisCoverageSummary coverage = AuthorityAnalysisCoverage.Evaluate(fixture.Snapshot);
        Assert.Contains(AuthorityAnalysisCoverage.EvidenceConflictReasonCode, coverage.ReasonCodes);
        Assert.False(coverage.CanAssertAbsence);
    }

    private sealed class ConflictFixture
    {
        private const string FirstConflict = "Finding merge conflict. FindingIds=[primary-a, absent-a]";
        internal const string OtherConflict = "Finding merge conflict. FindingIds=[primary-b, absent-b]";

        internal ScopeContext Scope { get; } = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
        };

        internal FindingsSnapshot Snapshot { get; } = new()
        {
            FindingsSnapshotId = Guid.NewGuid(),
            RunId = Guid.NewGuid(),
            Findings =
            [
                new Finding { FindingId = "primary-a", FindingType = "ObservedControl" },
                new Finding { FindingId = "primary-b", FindingType = "ObservedControl" },
                new Finding { FindingId = "conflict-a", FindingType = "FindingMergeConflict", Rationale = FirstConflict + " Triage row." },
                new Finding { FindingId = "conflict-b", FindingType = "FindingMergeConflict", Rationale = OtherConflict + " Triage row." },
            ],
            EngineFailures =
            [
                new FindingEngineFailure
                {
                    EngineType = "finding-merge-conflict",
                    Category = "Operations",
                    ExceptionType = "FindingMergeConflict",
                    ErrorMessage = FirstConflict,
                },
                new FindingEngineFailure
                {
                    EngineType = "finding-merge-conflict",
                    Category = "Operations",
                    ExceptionType = "FindingMergeConflict",
                    ErrorMessage = OtherConflict,
                },
            ],
        };

        internal Mock<IFindingsSnapshotRepository> Snapshots { get; } = new(MockBehavior.Strict);
        internal FindingMergeConflictResolutionService Service { get; }

        internal ConflictFixture()
        {
            var runs = new Mock<IRunRepository>(MockBehavior.Strict);
            runs.Setup(repository => repository.GetByIdAsync(Scope, Snapshot.RunId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new RunRecord { RunId = Snapshot.RunId, FindingsSnapshotId = Snapshot.FindingsSnapshotId });
            Snapshots.Setup(repository => repository.GetByIdAsync(Scope, Snapshot.FindingsSnapshotId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(Snapshot);
            Snapshots.Setup(repository => repository.SaveAsync(
                    Snapshot, It.IsAny<CancellationToken>(), null, null)).Returns(Task.CompletedTask);
            Service = new FindingMergeConflictResolutionService(runs.Object, Snapshots.Object);
        }
    }
}
