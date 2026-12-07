using ArchLucid.Application.Runs.Orchestration.Pipeline.Stages;
using ArchLucid.Application.Tests.InfraEvidence.SyntheticAzureWorlds;
using ArchLucid.Contracts.Analysis;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Analysis;
using ArchLucid.Core.Authority;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.InfraEvidence.AnalyticalCapabilities;
using ArchLucid.Core.Manifest;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Core.Scoping;
using ArchLucid.Decisioning.Services;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using ArchLucid.Core.Decisioning;
using ArchLucid.Decisioning.Feasibility;

using Moq;

using static ArchLucid.Core.InfraEvidence.AnalyticalCapabilities.ResourceAnalysisCoverage;

namespace ArchLucid.Application.Tests.Analysis;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class Fnd116AuthorityClassificationBypassRegressionTests
{
    private static readonly ProjectSnapshotScopeKey Scope = ProjectSnapshotScopeKey.Create(
        ProjectScopeKey.Create(new("11111111-1111-4111-8111-111111111111"), new("22222222-2222-4222-8222-222222222222"),
            new("33333333-3333-4333-8333-333333333333")), new("44444444-4444-4444-8444-444444444444"));

    [Fact]
    public void Favorable_resource_rows_do_not_establish_absence_when_a_scoped_conflict_remains()
    {
        Report report = new(
            new(Scope, new string('a', 64)),
            ResourceAnalysisCoverage.Capture.Complete,
            [
                new(new("/subscriptions/s/resourceGroups/g/providers/Microsoft.Storage/storageAccounts/safe", "Microsoft.Storage/storageAccounts", "safe"),
                    "data-protection", State.EvaluatedWithoutFindings, Reason.VerifiedEvaluation, 0, null),
                new(new("/subscriptions/s/resourceGroups/g/providers/Microsoft.Storage/storageAccounts/disputed", "Microsoft.Storage/storageAccounts", "disputed"),
                    "AllowBlobPublicAccess", State.Partial, Reason.UnresolvedEvidenceConflict, 0, null),
            ],
            true);

        Assert.Equal(AnalysisCoverageStates.Incomplete, report.CoverageState);
        Assert.False(report.CanAssertAbsence);

        ResourceAnalysisCoverageDetail detail = ResourceAnalysisCoverageProjection.Create(report)!;
        var snapshot = new FindingsSnapshot
        {
            GenerationStatus = FindingsSnapshotGenerationStatus.Complete,
            ResourceCoverage = detail,
        };

        Assert.True(AuthorityAnalysisCoverage.HasUnresolvedEvidenceConflict(snapshot));
        AnalysisCoverageSummary coverage = AuthorityAnalysisCoverage.Evaluate(snapshot);
        Assert.Contains(AuthorityAnalysisCoverage.EvidenceConflictReasonCode, coverage.ReasonCodes);
        Assert.False(coverage.CanAssertAbsence);
        Assert.NotEqual(AnalysisCoverageStates.Complete, coverage.State);
    }

    [Theory]
    [InlineData(true, FindingSeverity.Critical, true)]
    [InlineData(true, FindingSeverity.Info, false)]
    [InlineData(false, FindingSeverity.Info, true)]
    public void Recorded_conflict_blocks_decisioning_even_when_partial_halt_is_disabled(
        bool triageRowOnly, FindingSeverity severity, bool mutedAndApproved)
    {
        Guid runId = Guid.NewGuid();
        FindingsSnapshot snapshot = new()
        {
            FindingsSnapshotId = Guid.NewGuid(),
            RunId = runId,
            GenerationStatus = FindingsSnapshotGenerationStatus.Complete,
        };

        if (triageRowOnly)
        {
            snapshot.Findings.Add(new Finding
            {
                FindingId = "triage-only",
                FindingType = AuthorityAnalysisCoverage.MergeConflictFindingType,
                Category = "Security",
                Severity = severity,
                IsMuted = mutedAndApproved,
                HumanReviewStatus = mutedAndApproved ? FindingHumanReviewStatus.Approved : FindingHumanReviewStatus.Pending,
            });
        }
        else
        {
            snapshot.EngineFailures.Add(new FindingEngineFailure
            {
                EngineType = AuthorityAnalysisCoverage.MergeConflictEngineType,
                Category = "Cost",
                ExceptionType = "FindingMergeConflict",
                ErrorMessage = "Competing observations for the same member.",
            });
        }

        AuthorityPipelineDecisioningStage sut = CreateDecisioningStage(new AuthorityPipelineOptions { HaltOnPartialFindings = false });

        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() =>
            sut.EnforceFindingsReadyForDecisioning(snapshot, runId));

        Assert.Equal(AuthorityAnalysisCoverage.EvidenceConflictMessage, exception.Message);
        Assert.False(AuthorityAnalysisCoverage.Evaluate(snapshot).CanAssertAbsence);
    }

    [Fact]
    public void Synthetic_SecureNow_conflict_cannot_clear_gate_via_severity_or_review_disposition()
    {
        SyntheticAzureWorld world = SyntheticAzureWorldCatalog.PublicExposureVsPrivateEndpoint();
        var paths = world.Materialize(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var (path, _) = paths.Single(x => x.Path.PathId == SyntheticAzureWorldCatalog.PublicPathId);
        var snapshot = new FindingsSnapshot { GenerationStatus = FindingsSnapshotGenerationStatus.Complete };

        FindingsSnapshotAuthorityMerger.MergeAdditionalFindings(
            snapshot,
            [
                Observation("primary", "engine-a", "Observed public route.", FindingSeverity.Info, approved: true),
                Observation("alternate", "engine-b", "Independent observation reports no public route.", FindingSeverity.Critical, muted: true),
            ],
            TimeProvider.System);

        Assert.Contains(snapshot.Findings, finding => finding.FindingType == "FindingMergeConflict");
        Assert.True(AuthorityAnalysisCoverage.HasCommitBlockingFailures(snapshot));
        Assert.False(AuthorityAnalysisCoverage.Evaluate(snapshot).CanAssertAbsence);

        Finding Observation(string id, string engine, string rationale, FindingSeverity severity, bool muted = false, bool approved = false) =>
            new()
            {
                FindingId = id,
                FindingType = "SyntheticPathObservation",
                Category = "Network",
                EngineType = engine,
                PolicyRuleId = "synthetic-network-observation",
                Title = "Scoped synthetic path observation",
                Rationale = rationale,
                Severity = severity,
                IsMuted = muted,
                HumanReviewStatus = approved ? FindingHumanReviewStatus.Approved : FindingHumanReviewStatus.Pending,
                RelatedNodeIds = [path.PathId.ToString("D")],
            };
    }

    private static AuthorityPipelineDecisioningStage CreateDecisioningStage(AuthorityPipelineOptions options)
    {
        Mock<IOptionsMonitor<AuthorityPipelineOptions>> monitor = new();
        monitor.Setup(m => m.CurrentValue).Returns(options);

        return new AuthorityPipelineDecisioningStage(
            Mock.Of<IDecisionEngine>(),
            Mock.Of<IAuthorityPipelineStagePersistence>(),
            Mock.Of<ArchLucid.Application.ArchitectureIntelligence.IAuthorityClosedLoopStrengtheningPass>(),
            Mock.Of<ArchLucid.Application.ArchitectureIntelligence.IClosedLoopStrengtheningScoreSyncService>(),
            Mock.Of<IManifestHashService>(),
            monitor.Object,
            NullLogger<AuthorityPipelineDecisioningStage>.Instance,
            ArchLucid.Decisioning.Feasibility.NullDecisionIntakeTrailProvider.Instance);
    }
}