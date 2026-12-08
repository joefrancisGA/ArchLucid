using System.Text.Json;

using ArchLucid.Application.Analysis;
using ArchLucid.Application.Findings.FindingVerification;
using ArchLucid.Application.Integrations.Itsm.Outbound;
using ArchLucid.Application.Jobs;
using ArchLucid.Application.Tenancy;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Metadata;
using ArchLucid.Core.Audit;

using FluentAssertions;

using Moq;

namespace ArchLucid.Application.Tests.Jobs;

[Trait("Category", "Unit")]
public sealed class BackgroundJobWorkUnitExecutorTests
{
    [Fact]
    public async Task ExecuteAsync_AnalysisDocx_RecordsRunExportWithRequiredAudit()
    {
        const string runId = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
        Mock<IRunDetailQueryService> runDetail = new();
        runDetail.Setup(r => r.GetRunDetailAsync(runId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                new ArchitectureRunDetail
                {
                    Run = new ArchitectureRun
                    {
                        RunId = runId,
                        Status = ArchitectureRunStatus.Committed,
                        CurrentManifestVersion = "manifest-v1",
                    }
                });

        Mock<IArchitectureAnalysisService> analysis = new();
        ArchitectureAnalysisReport report = new();
        analysis.Setup(a => a.BuildAsync(It.IsAny<ArchitectureAnalysisRequest>(), It.IsAny<CancellationToken>())).ReturnsAsync(
            report);

        Mock<IArchitectureAnalysisDocxExportService> docx = new();
        docx.Setup(d => d.GenerateDocxAsync(report, It.IsAny<CancellationToken>())).ReturnsAsync([1, 2, 3]);

        Mock<IArchitectureAnalysisConsultingDocxExportService> consulting = new();
        Mock<IAuditService> audit = new();
        Mock<IRunExportAuditService> runExportAudit = new();
        runExportAudit
            .Setup(s => s.RecordAsync(
                runId,
                RunExportAuditNames.AnalysisReportDocxAsync,
                RunExportAuditNames.FormatDocx,
                "out.docx",
                null,
                null,
                false,
                RunExportAuditNames.ResolutionAsyncBackgroundJob,
                "manifest-v1",
                It.IsAny<PersistedAnalysisExportRequest>(),
                "byteCount=3",
                true,
                It.IsAny<Guid?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RunExportRecord { ExportRecordId = "exp1", RunId = runId });

        BackgroundJobWorkUnitExecutor sut = CreateSut(
            runDetail.Object,
            analysis.Object,
            docx.Object,
            consulting.Object,
            audit.Object,
            runExportAudit.Object);

        AnalysisReportDocxWorkUnit unit = new(
            new AnalysisReportDocxJobPayload { RunId = runId },
            "out.docx",
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document");

        BackgroundJobFile file = await sut.ExecuteAsync(unit, CancellationToken.None);

        file.Bytes.Should().Equal(1, 2, 3);
        runExportAudit.Verify(
            s => s.RecordAsync(
                runId,
                RunExportAuditNames.AnalysisReportDocxAsync,
                RunExportAuditNames.FormatDocx,
                "out.docx",
                null,
                null,
                false,
                RunExportAuditNames.ResolutionAsyncBackgroundJob,
                "manifest-v1",
                It.IsAny<PersistedAnalysisExportRequest>(),
                "byteCount=3",
                true,
                It.IsAny<Guid?>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
        audit.Verify(
            a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ExecuteAsync_ConsultingDocx_RecordsRunExportWithRequiredAudit()
    {
        const string runId = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";
        Mock<IRunDetailQueryService> runDetail = new();
        runDetail.Setup(r => r.GetRunDetailAsync(runId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                new ArchitectureRunDetail
                {
                    Run = new ArchitectureRun
                    {
                        RunId = runId,
                        Status = ArchitectureRunStatus.Committed,
                        CurrentManifestVersion = "manifest-c1",
                    }
                });

        Mock<IArchitectureAnalysisService> analysis = new();
        ArchitectureAnalysisReport report = new();
        analysis.Setup(a => a.BuildAsync(It.IsAny<ArchitectureAnalysisRequest>(), It.IsAny<CancellationToken>())).ReturnsAsync(
            report);

        Mock<IArchitectureAnalysisDocxExportService> docx = new();
        Mock<IArchitectureAnalysisConsultingDocxExportService> consulting = new();
        consulting.Setup(c => c.GenerateDocxAsync(report, It.IsAny<ConsultingDocxExportBranding?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([9]);

        Mock<IAuditService> audit = new();
        Mock<IRunExportAuditService> runExportAudit = new();
        runExportAudit
            .Setup(s => s.RecordAsync(
                runId,
                RunExportAuditNames.AnalysisReportConsultingDocxAsync,
                RunExportAuditNames.FormatDocx,
                "consult.docx",
                "sponsor",
                null,
                false,
                RunExportAuditNames.ResolutionAsyncBackgroundJob,
                "manifest-c1",
                It.Is<PersistedAnalysisExportRequest>(p => p.TemplateProfile == "sponsor"),
                "byteCount=1",
                true,
                It.IsAny<Guid?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RunExportRecord { ExportRecordId = "exp2", RunId = runId });

        BackgroundJobWorkUnitExecutor sut = CreateSut(
            runDetail.Object,
            analysis.Object,
            docx.Object,
            consulting.Object,
            audit.Object,
            runExportAudit.Object);

        ConsultingDocxWorkUnit unit = new(
            new ConsultingDocxJobPayload { RunId = runId, TemplateProfile = "sponsor" },
            "consult.docx",
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document");

        BackgroundJobFile file = await sut.ExecuteAsync(unit, CancellationToken.None);

        file.Bytes.Should().Equal(9);
        runExportAudit.VerifyAll();
        audit.Verify(
            a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ExecuteAsync_TenantDeletion_ReturnsJsonResult()
    {
        Guid tenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        Mock<ITenantDeletionService> tenantDeletion = new();
        tenantDeletion
            .Setup(t => t.DeleteTenantAsync(tenantId, It.IsAny<TenantDeletionInvocation>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                new TenantDeletionResult
                {
                    TenantId = tenantId,
                    SqlRowsDeleted = 3,
                    SqlRowCountsByTable = new Dictionary<string, int> { ["Tenants"] = 1 },
                    BlobsDeletedByContainer = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["golden-manifests"] = 2
                    }
                });

        BackgroundJobWorkUnitExecutor sut = CreateSut(
            Mock.Of<IRunDetailQueryService>(),
            Mock.Of<IArchitectureAnalysisService>(),
            Mock.Of<IArchitectureAnalysisDocxExportService>(),
            Mock.Of<IArchitectureAnalysisConsultingDocxExportService>(),
            Mock.Of<IAuditService>(),
            Mock.Of<IRunExportAuditService>(),
            tenantDeletion.Object);

        TenantDeletionWorkUnit unit = new(
            new TenantDeletionJobPayload(tenantId, "actor-id", "actor-name", "corr-1"));

        BackgroundJobFile file = await sut.ExecuteAsync(unit, CancellationToken.None);

        file.ContentType.Should().Be("application/json");
        file.FileName.Should().Be("tenant-deletion-result.json");
        JsonSerializer.Deserialize<TenantDeletionResult>(file.Bytes)!.SqlRowsDeleted.Should().Be(3);
    }

    [Fact]
    public async Task ExecuteAsync_ItsmOutboundCreateSucceeded_ReturnsJsonResultAndLogsAudit()
    {
        Mock<IAuditService> audit = new();
        Mock<IItsmOutboundIssueCreationService> itsmOutbound = new();

        Guid tenantId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        ItsmOutboundIssueCreationResult createResult = new()
        {
            Kind = ItsmOutboundCreateTerminalKind.Succeeded,
            ExternalKey = "DP-42",
            AuditEvents =
            [
                new AuditEvent { EventType = AuditEventTypes.IntegrationJiraIssueCreateSucceeded, CorrelationId = "c1" }
            ]
        };

        itsmOutbound
            .Setup(s => s.TryCreateForFindingAsync(
                ItsmOutboundIssueProvider.Jira,
                It.IsAny<ArchLucid.Core.Scoping.ScopeContext>(),
                "finding-1",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(createResult);

        BackgroundJobWorkUnitExecutor sut = CreateSut(
            Mock.Of<IRunDetailQueryService>(),
            Mock.Of<IArchitectureAnalysisService>(),
            Mock.Of<IArchitectureAnalysisDocxExportService>(),
            Mock.Of<IArchitectureAnalysisConsultingDocxExportService>(),
            audit.Object,
            Mock.Of<IRunExportAuditService>(),
            itsmOutbound: itsmOutbound.Object);

        ItsmOutboundCreateWorkUnit unit = new(
            new ItsmOutboundCreateJobPayload(
                tenantId,
                Guid.Parse("33333333-3333-3333-3333-333333333333"),
                Guid.Parse("44444444-4444-4444-4444-444444444444"),
                "finding-1",
                ItsmOutboundIssueProvider.Jira,
                "corr-itsm"));

        BackgroundJobFile file = await sut.ExecuteAsync(unit, CancellationToken.None);

        file.FileName.Should().Be("itsm-outbound-create-result.json");
        JsonSerializerOptions deserOpts = new() { PropertyNameCaseInsensitive = true };
        ItsmOutboundCreateJobResult? parsed = JsonSerializer.Deserialize<ItsmOutboundCreateJobResult>(file.Bytes, deserOpts);
        parsed.Should().NotBeNull();
        parsed!.Kind.Should().Be(ItsmOutboundCreateTerminalKind.Succeeded);
        parsed.ExternalKey.Should().Be("DP-42");

        audit.Verify(
            a => a.LogAsync(
                It.Is<AuditEvent>(e => e.EventType == AuditEventTypes.IntegrationJiraIssueCreateSucceeded),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Theory]
    [InlineData(ItsmOutboundIssueProvider.Jira, ItsmOutboundCreateTerminalKind.VendorError)]
    [InlineData(ItsmOutboundIssueProvider.ServiceNow, ItsmOutboundCreateTerminalKind.VendorError)]
    [InlineData(ItsmOutboundIssueProvider.AzureBoards, ItsmOutboundCreateTerminalKind.VendorError)]
    [InlineData(ItsmOutboundIssueProvider.AzureBoards, ItsmOutboundCreateTerminalKind.CorrelationPersistenceFailed)]
    public async Task ExecuteAsync_ItsmOutboundCreateFailure_ReturnsTerminalResultWithoutRequestingRetry(
        ItsmOutboundIssueProvider provider,
        ItsmOutboundCreateTerminalKind kind)
    {
        int? statusCode = kind == ItsmOutboundCreateTerminalKind.VendorError ? 503 : null;
        string? externalKey = kind == ItsmOutboundCreateTerminalKind.CorrelationPersistenceFailed ? "42" : null;

        Mock<IItsmOutboundIssueCreationService> itsmOutbound = new();
        itsmOutbound
            .Setup(s => s.TryCreateForFindingAsync(
                provider,
                It.IsAny<ArchLucid.Core.Scoping.ScopeContext>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                new ItsmOutboundIssueCreationResult
                {
                    Kind = kind,
                    VendorStatusCode = statusCode,
                    ExternalKey = externalKey,
                    UserMessage = "upstream unavailable",
                    AuditEvents =
                    [
                        new AuditEvent { EventType = AuditEventTypes.IntegrationJiraIssueCreateFailed }
                    ]
                });

        BackgroundJobWorkUnitExecutor sut = CreateSut(
            Mock.Of<IRunDetailQueryService>(),
            Mock.Of<IArchitectureAnalysisService>(),
            Mock.Of<IArchitectureAnalysisDocxExportService>(),
            Mock.Of<IArchitectureAnalysisConsultingDocxExportService>(),
            Mock.Of<IAuditService>(),
            Mock.Of<IRunExportAuditService>(),
            itsmOutbound: itsmOutbound.Object);

        ItsmOutboundCreateWorkUnit unit = new(
            new ItsmOutboundCreateJobPayload(
                Guid.NewGuid(),
                Guid.NewGuid(),
                Guid.NewGuid(),
                "finding-x",
                provider,
                null));

        BackgroundJobFile file = await sut.ExecuteAsync(unit, CancellationToken.None);
        JsonSerializerOptions options = new() { PropertyNameCaseInsensitive = true };
        ItsmOutboundCreateJobResult? result = JsonSerializer.Deserialize<ItsmOutboundCreateJobResult>(file.Bytes, options);
        result.Should().NotBeNull();
        result!.Kind.Should().Be(kind);
        result.VendorStatusCode.Should().Be(statusCode);
        result.ExternalKey.Should().Be(externalKey);
    }

    [Fact]
    public async Task ExecuteAsync_FindingVerification_ReturnsJsonResult()
    {
        Guid runId = Guid.Parse("88888888-8888-8888-8888-888888888888");
        Guid reportId = Guid.Parse("99999999-9999-9999-9999-999999999999");
        Guid tenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        Guid workspaceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        Guid projectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");

        Mock<IFindingVerificationService> findingVerification = new();
        findingVerification
            .Setup(service => service.CreateReportAsync(
                It.IsAny<ArchLucid.Core.Scoping.ScopeContext>(),
                runId,
                It.IsAny<CreateFindingVerificationReportRequest>(),
                "operator@test",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                new FindingVerificationCreateReportResult
                {
                    CreatedNewReport = true,
                    Response = new FindingVerificationReportResponse
                    {
                        ReportId = reportId,
                        RunId = runId,
                        SourceManifestHash = "sha256-demo",
                        ReportHash = "sha256-report-hash",
                        CreatedUtc = DateTime.UtcNow,
                        Results = [],
                    },
                });

        BackgroundJobWorkUnitExecutor sut = CreateSut(
            Mock.Of<IRunDetailQueryService>(),
            Mock.Of<IArchitectureAnalysisService>(),
            Mock.Of<IArchitectureAnalysisDocxExportService>(),
            Mock.Of<IArchitectureAnalysisConsultingDocxExportService>(),
            Mock.Of<IAuditService>(),
            Mock.Of<IRunExportAuditService>(),
            findingVerification: findingVerification.Object);

        FindingVerificationWorkUnit unit = new(
            new FindingVerificationJobPayload(
                tenantId,
                workspaceId,
                projectId,
                runId,
                null,
                "operator@test",
                "finding-verification:corr"));

        BackgroundJobFile file = await sut.ExecuteAsync(unit, CancellationToken.None);

        file.FileName.Should().Be("finding-verification-report.json");
        file.ContentType.Should().Be("application/json");

        FindingVerificationReportResponse? parsed =
            JsonSerializer.Deserialize<FindingVerificationReportResponse>(file.Bytes);

        parsed.Should().NotBeNull();
        parsed!.ReportId.Should().Be(reportId);
        parsed.RunId.Should().Be(runId);
    }

    [Fact]
    public async Task ExecuteAsync_without_scope_resolver_fails_closed()
    {
        BackgroundJobWorkUnitExecutor sut = new(
            Mock.Of<IRunDetailQueryService>(),
            Mock.Of<IArchitectureAnalysisService>(),
            Mock.Of<IArchitectureAnalysisDocxExportService>(),
            Mock.Of<IArchitectureAnalysisConsultingDocxExportService>(),
            Mock.Of<IAuditService>(),
            Mock.Of<IRunExportAuditService>(),
            Mock.Of<ITenantDeletionService>(),
            Mock.Of<IItsmOutboundIssueCreationService>(),
            Mock.Of<IFindingVerificationService>());

        Func<Task> act = () => sut.ExecuteAsync(
            new TenantDeletionWorkUnit(
                new TenantDeletionJobPayload(Guid.NewGuid(), "actor-id", "actor-name", "corr-omit-resolver")),
            CancellationToken.None);

        await act.Should()
            .ThrowAsync<InvalidOperationException>()
            .WithMessage("*IBackgroundJobWorkUnitScopeResolver was not provided*");
    }

    private static BackgroundJobWorkUnitExecutor CreateSut(
        IRunDetailQueryService runDetail,
        IArchitectureAnalysisService analysis,
        IArchitectureAnalysisDocxExportService docx,
        IArchitectureAnalysisConsultingDocxExportService consulting,
        IAuditService audit,
        IRunExportAuditService runExportAudit,
        ITenantDeletionService? tenantDeletion = null,
        IItsmOutboundIssueCreationService? itsmOutbound = null,
        IFindingVerificationService? findingVerification = null) =>
        new(
            runDetail,
            analysis,
            docx,
            consulting,
            audit,
            runExportAudit,
            tenantDeletion ?? Mock.Of<ITenantDeletionService>(),
            itsmOutbound ?? Mock.Of<IItsmOutboundIssueCreationService>(),
            findingVerification ?? Mock.Of<IFindingVerificationService>(),
            Mock.Of<IBackgroundJobWorkUnitScopeResolver>());
}
