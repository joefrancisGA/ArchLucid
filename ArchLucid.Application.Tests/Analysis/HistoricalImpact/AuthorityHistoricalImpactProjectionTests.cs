using ArchLucid.Application.Analysis.HistoricalImpact;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Persistence.Context;
using ArchLucid.Contracts.Persistence.Graph;
using ArchLucid.Core.Analysis.HistoricalImpact;
using ArchLucid.Core.Manifest;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Audit;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Orchestration.AnalysisRecovery;
using ArchLucid.Persistence.Queries;

using Moq;

using static ArchLucid.Core.Analysis.HistoricalImpact.HistoricalLineage;

namespace ArchLucid.Application.Tests.Analysis.HistoricalImpact;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class AuthorityHistoricalImpactProjectionTests
{
    [Theory]
    [InlineData("verified")]
    [InlineData("wrong_output")]
    [InlineData("bad_seal")]
    [InlineData("wrong_project")]
    [InlineData("recorded_negative")]
    [InlineData("legacy_empty")]
    public async Task Retained_findings_follow_bound_stages_and_ruleset_applies_only_after_findings(string test)
    {
        ScopeContext scope = new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        ProjectScopeKey key = ProjectScopeKey.From(scope);
        string digest = new('A', 64);
        var manifest = new ManifestDocument
        {
            TenantId = key.TenantId, WorkspaceId = key.WorkspaceId,
            ProjectId = test == "wrong_project" ? Guid.NewGuid() : key.ProjectId,
            RunId = Guid.NewGuid(), ManifestId = Guid.NewGuid(), ContextSnapshotId = Guid.NewGuid(),
            GraphSnapshotId = Guid.NewGuid(), FindingsSnapshotId = Guid.NewGuid(), ManifestHash = digest,
            RuleSetId = "ruleset", RuleSetVersion = "1.0", RuleSetHash = digest
        };
        var detail = new RunDetailDto
        {
            Run = new RunRecord
            {
                RunId = manifest.RunId, TenantId = key.TenantId, WorkspaceId = key.WorkspaceId, ScopeProjectId = key.ProjectId,
                GoldenManifestId = manifest.ManifestId, LegacyRunStatus = "Committed", CompletedUtc = DateTime.UnixEpoch,
                ContextSnapshotId = manifest.ContextSnapshotId, GraphSnapshotId = manifest.GraphSnapshotId,
                FindingsSnapshotId = manifest.FindingsSnapshotId
            },
            GoldenManifest = manifest,
            ContextSnapshot = new ContextSnapshot { SnapshotId = manifest.ContextSnapshotId, RunId = manifest.RunId },
            GraphSnapshot = new GraphSnapshot
            {
                GraphSnapshotId = manifest.GraphSnapshotId, RunId = manifest.RunId, ContextSnapshotId = manifest.ContextSnapshotId
            },
            FindingsSnapshot = new FindingsSnapshot
            {
                FindingsSnapshotId = manifest.FindingsSnapshotId, RunId = manifest.RunId, GraphSnapshotId = manifest.GraphSnapshotId,
                ContextSnapshotId = manifest.ContextSnapshotId, Findings = [new Finding { FindingId = "finding-one" }]
            }
        };
        Mock<IAuthorityQueryService> runs = new(MockBehavior.Strict);
        runs.Setup(service => service.GetRunDetailAsync(scope, manifest.RunId, CancellationToken.None, false)).ReturnsAsync(detail);
        Mock<IManifestHashService> hasher = new(MockBehavior.Strict);
        hasher.Setup(service => service.ComputeHash(manifest)).Returns(test == "bad_seal" ? new string('B', 64) : digest);
        Mock<IAnalysisRecoveryRepository> checkpoints = new();
        checkpoints.Setup(service => service.ReadAsync(
                new AnalysisRecoveryStageKey(key, "authority", manifest.RunId, "context_ingestion"), CancellationToken.None))
            .ReturnsAsync(new AnalysisRecoveryClaim
            {
                State = "succeeded", InputVersion = digest,
                ResultReference = (test == "wrong_output" ? Guid.NewGuid() : manifest.ContextSnapshotId).ToString("D")
            });
        if (test is "recorded_negative" or "legacy_empty")
        {
            detail.FindingsSnapshot.Findings = [];
            detail.FindingsSnapshot.CreatedUtc = DateTime.UnixEpoch;
            if (test == "recorded_negative")
                detail.FindingsSnapshot.GenerationStatus = FindingsSnapshotGenerationStatus.Complete;
        }

        Mock<IAuditRepository> audit = new();
        audit.Setup(repo => repo.GetFilteredAsync(key.TenantId, key.WorkspaceId, key.ProjectId,
            It.IsAny<ArchLucid.Core.Audit.AuditEventFilter>(), CancellationToken.None)).ReturnsAsync([]);
        var sut = new AuthorityHistoricalImpactProjection(runs.Object, hasher.Object, checkpoints.Object, audit.Object);

        var source = await sut.ReadAsync(scope, manifest.RunId, CancellationToken.None);

        if (test is "bad_seal" or "wrong_project")
        {
            Assert.Null(source);
            checkpoints.VerifyNoOtherCalls();
            return;
        }

        Assert.NotNull(source);
        var index = new HistoricalReverseDependencyIndex(key, source.Records.Select(record => record.Bind(key)));
        var input = new Defect(ComponentKind.Configuration, "authority.context_ingestion.input-binding", [], [digest]);
        var policy = new Defect(ComponentKind.Policy, "ruleset", ["1.0"], [digest]);
        ImpactState expected = test == "wrong_output" ? ImpactState.UnknownLineage : ImpactState.ConfirmedExposure;
        if (test is not ("recorded_negative" or "legacy_empty"))
            Assert.Equal(expected, Assert.Single(index.Assess(key, input), item => item.Kind == RecordKind.Finding).State);
        Assert.Equal(ImpactState.ConfirmedExposure, Assert.Single(index.Assess(key, policy), item => item.Kind == RecordKind.Assessment).State);
        if (test is not ("recorded_negative" or "legacy_empty"))
            Assert.Equal(ImpactState.UnknownLineage, Assert.Single(index.Assess(key, policy), item => item.Kind == RecordKind.Finding).State);
        if (test == "recorded_negative")
            Assert.Equal(ImpactState.ConfirmedExposure, Assert.Single(index.Assess(key, input), item => item.Kind == RecordKind.NegativeConclusion).State);
        else
            Assert.DoesNotContain(source.Records, item => item.Kind == RecordKind.NegativeConclusion);
    }
}
