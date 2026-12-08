using ArchLucid.Application;
using ArchLucid.Application.Explanation;
using ArchLucid.Application.Findings;
using ArchLucid.Application.Governance;
using ArchLucid.Application.Integrations.Itsm;
using ArchLucid.Application.Integrations.Itsm.Outbound;
using ArchLucid.Application.Reporting;
using ArchLucid.Application.Runs.Query;
using ArchLucid.Application.Runs.Query.Stages;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Metadata;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Manifest;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Manifest;
using ArchLucid.Persistence.Models;
using ArchLucid.Core.Persistence.ApplicationPorts.Findings;
using ArchLucid.Core.Persistence.ApplicationPorts.Governance;
using ArchLucid.Core.Persistence.ApplicationPorts.Runs;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Queries;

using FluentAssertions;

using Moq;

using static ArchLucid.Application.Tests.Integrations.Itsm.Outbound.ItsmOutboundConnectorTestFixture;

namespace ArchLucid.Application.Tests.Runs.Query;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class RunFindingsQueryServiceExportTests
{
    [Theory]
    [InlineData(true, true)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task Scoped_committed_snapshot_is_exported_only_for_the_exact_run(bool sameProject, bool matchesSeal)
    {
        var scope = new ScopeContext { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        Guid runId = Guid.NewGuid(), snapshotId = Guid.NewGuid();
        string key = runId.ToString("N");
        var run = new RunRecord
        {
            RunId = runId, TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId,
            ScopeProjectId = sameProject ? scope.ProjectId : Guid.NewGuid(), FindingsSnapshotId = snapshotId,
        };
        Mock<IRunDetailQueryService> details = new();
        details.Setup(x => x.GetRunDetailForOperatorEnrichAsync(key, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ArchitectureRunDetail
            {
                Run = new ArchitectureRun { RunId = key, Status = ArchitectureRunStatus.Committed }, Manifest = new GoldenManifest(),
                AuthorityLifecyclePhase = AuthorityRunLifecyclePhase.Complete,
            });
        Mock<IAuthorityQueryService> authority = new();
        authority.Setup(x => x.GetRunDetailForManifestCompareAsync(scope, runId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RunDetailDto
            {
                Run = run,
                GoldenManifest = new ManifestDocument
                {
                    ManifestHash = "fixture-seal", FindingsSnapshotId = matchesSeal ? snapshotId : Guid.NewGuid(),
                },
            });
        Mock<IManifestHashService> hashes = new();
        hashes.Setup(x => x.ComputeHash(It.IsAny<ManifestDocument>())).Returns("fixture-seal");
        Mock<IRunRepository> runs = new();
        runs.Setup(x => x.GetByIdAsync(scope, runId, It.IsAny<CancellationToken>())).ReturnsAsync(run);
        Mock<IFindingsSnapshotRepository> snapshots = new();
        snapshots.Setup(x => x.GetByIdAsync(scope, snapshotId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FindingsSnapshot
            {
                FindingsSnapshotId = snapshotId, RunId = runId,
                Findings = [new Finding
                {
                    FindingId = "authority-only", Title = "Scoped authority finding", Classification = FindingClassification.DecisionGradeFinding,
                }],
            });
        Mock<IRunFindingExternalTrackingReadRepository> tracking = new();
        tracking.Setup(x => x.ListForFindingsAsync(scope.TenantId, snapshotId, It.Is<IReadOnlyList<string>>(ids =>
                ids.Count == 1 && ids[0] == "authority-only"), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, RunFindingExternalTrackingReadRow>());
        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(x => x.GetCurrentScope()).Returns(scope);
        var sut = new RunFindingsCsvExportStage(details.Object, runs.Object, snapshots.Object,
            new RunFindingExternalTrackingEnrichmentService(tracking.Object,
                new ItsmExternalTicketUrlBuilder(Mock.Of<IExternalTicketConnectorRegistry>())),
            scopeProvider.Object, authority.Object, hashes.Object, new ExportFormatterService());

        RunFindingsCsvExportQueryResult result = await sut.ExportRunFindingsCsvAsync(key, CancellationToken.None);

        if (sameProject && matchesSeal)
        {
            Assert.Equal(RunFindingsQueryOutcome.Success, result.Outcome);
            Assert.Equal(1, result.FindingCount);
            Assert.Contains("Scoped authority finding", System.Text.Encoding.UTF8.GetString(Assert.IsType<byte[]>(result.CsvBytes)));
        }
        else
        {
            Assert.Equal(RunFindingsQueryOutcome.Conflict, result.Outcome);
            Assert.Null(result.CsvBytes);
            snapshots.VerifyNoOtherCalls();
            tracking.VerifyNoOtherCalls();
        }
    }

    [Fact]
    public async Task ExportRunFindingsCsvAsync_returns_conflict_when_run_not_committed()
    {
        const string runId = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";

        ArchitectureRunDetail detail = new()
        {
            Run = new ArchitectureRun
            {
                RunId = runId,
                Status = ArchitectureRunStatus.ReadyForCommit
            },
            Manifest = null
        };

        Mock<IRunDetailQueryService> runDetails = new();
        runDetails
            .Setup(x => x.GetRunDetailForOperatorEnrichAsync(runId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(detail);

        RunFindingsQueryService sut = CreateSut(runDetails.Object);

        RunFindingsCsvExportQueryResult result =
            await sut.ExportRunFindingsCsvAsync(runId, CancellationToken.None);

        result.Outcome.Should().Be(RunFindingsQueryOutcome.Conflict);
        result.ProblemDetail.Should().Contain("finalized review");
        result.CsvBytes.Should().BeNull();
    }

    private static RunFindingsQueryService CreateSut(IRunDetailQueryService runDetailQueryService)
    {
        Mock<IRunFindingExternalTrackingReadRepository> trackingRead = new();
        trackingRead
            .Setup(r => r.ListForFindingsAsync(
                It.IsAny<Guid>(),
                It.IsAny<Guid?>(),
                It.IsAny<IReadOnlyList<string>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, RunFindingExternalTrackingReadRow>());

        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(p => p.GetCurrentScope()).Returns(new ScopeContext
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid()
        });

        return new RunFindingsQueryService(
            new RunFindingsListStage(
                Mock.Of<IRunRepository>(),
                Mock.Of<IFindingsSnapshotRepository>(),
                new RunFindingExternalTrackingEnrichmentService(
                    trackingRead.Object,
                    UrlBuilder(new IntegrationsItsmOutboundOptions
                    {
                        Jira = new JiraItsmOutboundOptions { CloudBaseUrl = "https://example.atlassian.net" }
                    })),
                scopeProvider.Object),
            new RunFindingsCsvExportStage(
                runDetailQueryService,
                Mock.Of<IRunRepository>(),
                Mock.Of<IFindingsSnapshotRepository>(),
                new RunFindingExternalTrackingEnrichmentService(
                    trackingRead.Object,
                    UrlBuilder(new IntegrationsItsmOutboundOptions
                    {
                        Jira = new JiraItsmOutboundOptions { CloudBaseUrl = "https://example.atlassian.net" }
                    })),
                scopeProvider.Object,
                Mock.Of<IAuthorityQueryService>(),
                Mock.Of<IManifestHashService>(),
                new ExportFormatterService()),
            new RunFindingsInspectStage(
                Mock.Of<IRunRepository>(),
                Mock.Of<ArchLucid.Persistence.Interfaces.IFindingInspectReadRepository>(),
                Mock.Of<IFindingTrustLabelMapper>(),
                Mock.Of<IReasoningSummaryBuilder>(),
                scopeProvider.Object,
                Mock.Of<IAuthorityQueryService>(),
                new ConditionalRiskAcceptanceFindingDispositionSuppressionResolver(
                    Mock.Of<ArchLucid.Persistence.Data.Repositories.IRiskExceptionRepository>(),
                    Mock.Of<IConditionalRiskAcceptanceLifecycleStore>(),
                    TimeProvider.System)),
            Mock.Of<IRunRepository>(),
            Mock.Of<ArchLucid.Application.Explanation.IFindingEvidenceChainService>(),
            scopeProvider.Object);
    }
}
