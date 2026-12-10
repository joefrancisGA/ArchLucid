using System.Security.Claims;

using ArchLucid.Api.Controllers.Authority;
using ArchLucid.Api.Contracts;
using ArchLucid.Api.Support;
using ArchLucid.Application.Analysis;
using ArchLucid.Application.Architecture;
using ArchLucid.Application.Common;
using ArchLucid.Application.Findings.FindingVerification;
using ArchLucid.Application.InfraEvidence.Branding;
using ArchLucid.Application.Runs;
using ArchLucid.ArtifactSynthesis.Models;
using ArchLucid.ArtifactSynthesis.Packaging;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Metadata;
using ArchLucid.Contracts.User;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Authorization;
using ArchLucid.Core.Diagrams;
using ArchLucid.Core.Manifest;
using ArchLucid.Core.Persistence.ApplicationPorts.Architecture;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Core.Scoping;
using ArchLucid.Decisioning.CareerArtifacts;
using ArchLucid.Host.Core.Coordination.Export;
using ArchLucid.Persistence.Coordination.Export;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Queries;
using ArchLucid.TestSupport.SealedManifest;

using FluentAssertions;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.Api.Tests.Controllers;

[Trait("Category", "Unit")]
public sealed class ArtifactExportControllerRunExportTests
{
    private const string RequesterObjectId = "dddddddd-dddd-dddd-dddd-dddddddddddd";
    private static readonly Guid RequesterId = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee");

    private const string ValidDestination =
        "https://acct.blob.core.windows.net/exports/archlucid.zip?sv=2022-11-02&ss=b&srt=sco&sp=w&se=2099-01-01T00:00:00Z&sig=placeholder";

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task BlobExportRequesterBinding_denies_unverifiable_request_before_cache_or_enqueue(bool missingOid)
    {
        Guid runId = Guid.NewGuid();
        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid()
        };
        Mock<IRunExportBlobPushAuthorization> authorization = new(MockBehavior.Strict);
        if (!missingOid)
            authorization.Setup(a => a.AuthorizeAsync(scope, runId, "jwt:" + RequesterObjectId, null, CancellationToken.None))
                .ReturnsAsync((Guid?)null);
        ArtifactExportController controller = CreateController(
            out Mock<IAuthorityQueryService> authority, out Mock<IAuditService> audit,
            out Mock<IRunExportBlobPushOutboxRepository> outbox, scope, blobPushAuthorization: authorization.Object);
        if (missingOid)
            controller.HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.Name, "jwt:" + RequesterObjectId)], "Test"));

        IActionResult result = await controller.PushRunExportToBlob(
            runId, new RunExportBlobPushRequest { DestinationSasUrl = ValidDestination });

        result.Should().BeOfType<ObjectResult>().Which.StatusCode.Should().Be(StatusCodes.Status404NotFound);
        authorization.Verify(a => a.AuthorizeAsync(scope, runId, "jwt:" + RequesterObjectId, null, CancellationToken.None),
            missingOid ? Times.Never() : Times.Once());
        authorization.VerifyNoOtherCalls();
        authority.VerifyNoOtherCalls();
        audit.VerifyNoOtherCalls();
        outbox.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task OutboundExportShareDenial_returns_404_before_evidence_or_outbound_work(bool pushToBlob)
    {
        using CancellationTokenSource cancellation = new();
        CancellationToken ct = cancellation.Token;
        Guid runId = Guid.NewGuid();
        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid()
        };
        Mock<IArchitectureShareAccessGate> gate = new(MockBehavior.Strict);
        Mock<IArtifactPackagingService> packaging = new(MockBehavior.Strict);
        Mock<ITerraformGitHubPrService> terraform = new(MockBehavior.Strict);
        ArtifactExportController controller = CreateController(
            out Mock<IAuthorityQueryService> authority,
            out Mock<IAuditService> audit,
            out Mock<IRunExportBlobPushOutboxRepository> outbox,
            scope,
            artifactPackagingService: packaging.Object,
            terraformGitHubPrService: terraform.Object,
            architectureShareAccessGate: gate.Object);
        IActionResult denial = ArchitectureShareNotVisibleAsNotFoundResponsePolicy.RunNotFound(controller, runId);
        gate.Setup(g => g.EnsureRunReadAllowedAsync(controller, controller.User, scope, runId, ct))
            .ReturnsAsync(denial);

        IActionResult response = pushToBlob
            ? await controller.PushRunExportToBlob(
                runId, new RunExportBlobPushRequest { DestinationSasUrl = ValidDestination }, ct)
            : await controller.CreateTerraformPr(runId, ct);

        response.Should().BeSameAs(denial);
        response.Should().BeOfType<ObjectResult>().Which.StatusCode.Should().Be(StatusCodes.Status404NotFound);
        gate.Verify(g => g.EnsureRunReadAllowedAsync(controller, controller.User, scope, runId, ct), Times.Once);
        gate.VerifyNoOtherCalls();
        authority.VerifyNoOtherCalls();
        audit.VerifyNoOtherCalls();
        outbox.VerifyNoOtherCalls();
        packaging.VerifyNoOtherCalls();
        terraform.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task PushRunExportToBlob_returns_400_when_destination_is_rejected()
    {
        ArtifactExportController sut = CreateController(
            out _,
            out _,
            out Mock<IRunExportBlobPushOutboxRepository> outbox);

        IActionResult result = await sut.PushRunExportToBlob(
            Guid.NewGuid(),
            new RunExportBlobPushRequest { DestinationSasUrl = "https://127.0.0.1/evil?sas=token" },
            CancellationToken.None);

        result.Should().BeOfType<ObjectResult>().Which.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
        outbox.Verify(
            o => o.EnqueueAsync(
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<Guid>(),
                It.IsAny<bool>(),
                It.IsAny<bool>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task PushRunExportToBlob_returns_400_when_destination_has_percent_encoded_userinfo()
    {
        ArtifactExportController sut = CreateController(
            out _,
            out _,
            out Mock<IRunExportBlobPushOutboxRepository> outbox);

        IActionResult result = await sut.PushRunExportToBlob(
            Guid.NewGuid(),
            new RunExportBlobPushRequest
            {
                DestinationSasUrl = "https://user%3Apass%40acct.blob.core.windows.net/exports/run.zip?sas=token",
            },
            CancellationToken.None);

        result.Should().BeOfType<ObjectResult>().Which.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
        outbox.Verify(
            o => o.EnqueueAsync(
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<Guid>(),
                It.IsAny<bool>(),
                It.IsAny<bool>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task PushRunExportToBlob_returns_400_when_destination_has_uppercase_percent_encoded_blob_host()
    {
        ArtifactExportController sut = CreateController(
            out _,
            out _,
            out Mock<IRunExportBlobPushOutboxRepository> outbox);

        IActionResult result = await sut.PushRunExportToBlob(
            Guid.NewGuid(),
            new RunExportBlobPushRequest
            {
                DestinationSasUrl =
                    "https://acct.BLOB%2ECORE%2Ewindows%2enet/exports/run.zip?sas=token",
            },
            CancellationToken.None);

        result.Should().BeOfType<ObjectResult>().Which.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
        outbox.Verify(
            o => o.EnqueueAsync(
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<Guid>(),
                It.IsAny<bool>(),
                It.IsAny<bool>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task DownloadTerraformAdvisoryExport_returns_404_when_run_has_no_committed_manifest()
    {
        Guid runId = Guid.NewGuid();
        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid()
        };

        Mock<IArtifactPackagingService> packaging = new();
        packaging
            .Setup(p => p.BuildTerraformAdvisoryPlaceholderExport(It.IsAny<Guid>()))
            .Returns(new ArtifactPackage
            {
                Content = [0x50, 0x4b],
                ContentType = "application/zip",
                PackageFileName = "terraform.zip"
            });

        ArtifactExportController sut = CreateController(
            out Mock<IAuthorityQueryService> authority,
            out Mock<IAuditService> audit,
            out _,
            scope,
            artifactPackagingService: packaging.Object);

        authority
            .Setup(q => q.GetRunDetailAsync(scope, runId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RunDetailDto
            {
                Run = new RunRecord { RunId = runId },
                GoldenManifest = null
            });

        IActionResult result = await sut.DownloadTerraformAdvisoryExport(runId, CancellationToken.None);

        result.Should().BeOfType<ObjectResult>().Which.StatusCode.Should().Be(StatusCodes.Status404NotFound);
        packaging.Verify(p => p.BuildTerraformAdvisoryPlaceholderExport(It.IsAny<Guid>()), Times.Never);
        audit.Verify(
            a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task CreateTerraformPr_returns_404_when_run_has_no_committed_manifest()
    {
        Guid runId = Guid.NewGuid();
        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid()
        };

        Mock<IArtifactPackagingService> packaging = new();
        packaging
            .Setup(p => p.BuildTerraformAdvisoryPlaceholderExport(It.IsAny<Guid>()))
            .Returns(new ArtifactPackage
            {
                Content = [0x50, 0x4b],
                ContentType = "application/zip",
                PackageFileName = "terraform.zip"
            });

        Mock<ITerraformGitHubPrService> terraformPr = new();

        ArtifactExportController sut = CreateController(
            out Mock<IAuthorityQueryService> authority,
            out _,
            out _,
            scope,
            artifactPackagingService: packaging.Object,
            terraformGitHubPrService: terraformPr.Object);

        authority
            .Setup(q => q.GetRunDetailAsync(scope, runId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RunDetailDto
            {
                Run = new RunRecord { RunId = runId },
                GoldenManifest = null
            });

        IActionResult result = await sut.CreateTerraformPr(runId, CancellationToken.None);

        result.Should().BeOfType<ObjectResult>().Which.StatusCode.Should().Be(StatusCodes.Status404NotFound);
        packaging.Verify(p => p.BuildTerraformAdvisoryPlaceholderExport(It.IsAny<Guid>()), Times.Never);
        terraformPr.Verify(
            t => t.CreatePrAsync(It.IsAny<Guid>(), It.IsAny<byte[]>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task DownloadTerraformAdvisoryExport_returns_409_when_authority_lifecycle_not_complete()
    {
        Guid runId = Guid.NewGuid();
        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid()
        };

        ManifestDocument manifest = new() { ManifestId = Guid.NewGuid() };
        IManifestHashService manifestHashService = SealedManifestHashTestSupport.CreateManifestHashService();
        manifest.ManifestHash = manifestHashService.ComputeHash(manifest);

        Mock<IArtifactPackagingService> packaging = new();

        ArtifactExportController sut = CreateController(
            out Mock<IAuthorityQueryService> authority,
            out Mock<IAuditService> audit,
            out _,
            scope,
            artifactPackagingService: packaging.Object,
            manifestHashService: manifestHashService);

        authority
            .Setup(q => q.GetRunDetailAsync(scope, runId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RunDetailDto
            {
                Run = new RunRecord
                {
                    RunId = runId,
                    GoldenManifestId = manifest.ManifestId,
                    LegacyRunStatus = nameof(ArchitectureRunStatus.ReadyForCommit),
                },
                GoldenManifest = manifest,
            });

        IActionResult result = await sut.DownloadTerraformAdvisoryExport(runId, CancellationToken.None);

        result.Should().BeOfType<ObjectResult>().Which.StatusCode.Should().Be(StatusCodes.Status409Conflict);
        packaging.Verify(p => p.BuildTerraformAdvisoryPlaceholderExport(It.IsAny<Guid>()), Times.Never);
        audit.Verify(
            a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task CreateTerraformPr_returns_409_when_authority_lifecycle_not_complete()
    {
        Guid runId = Guid.NewGuid();
        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid()
        };

        Mock<IArtifactPackagingService> packaging = new();
        Mock<ITerraformGitHubPrService> terraformPr = new();

        ArtifactExportController sut = CreateController(
            out Mock<IAuthorityQueryService> authority,
            out _,
            out _,
            scope,
            artifactPackagingService: packaging.Object,
            terraformGitHubPrService: terraformPr.Object);

        authority
            .Setup(q => q.GetRunDetailAsync(scope, runId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RunDetailDto
            {
                Run = new RunRecord
                {
                    RunId = runId,
                    GoldenManifestId = Guid.NewGuid(),
                    LegacyRunStatus = nameof(ArchitectureRunStatus.ReadyForCommit),
                },
                GoldenManifest = new ManifestDocument { ManifestId = Guid.NewGuid() },
            });

        IActionResult result = await sut.CreateTerraformPr(runId, CancellationToken.None);

        result.Should().BeOfType<ObjectResult>().Which.StatusCode.Should().Be(StatusCodes.Status409Conflict);
        packaging.Verify(p => p.BuildTerraformAdvisoryPlaceholderExport(It.IsAny<Guid>()), Times.Never);
        terraformPr.Verify(
            t => t.CreatePrAsync(It.IsAny<Guid>(), It.IsAny<byte[]>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task DownloadTerraformAdvisoryExport_returns_409_when_working_career_simulator_unlabeled()
    {
        Guid runId = Guid.NewGuid();
        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid()
        };

        Mock<IArtifactPackagingService> packaging = new();

        ArtifactExportController sut = CreateController(
            out Mock<IAuthorityQueryService> authority,
            out Mock<IAuditService> audit,
            out _,
            scope,
            artifactPackagingService: packaging.Object,
            manifestHashService: SealedManifestHashTestSupport.CreateManifestHashService(),
            runDetailQueryService: CreateBlockedSimulatorRunDetails(runId));

        authority
            .Setup(q => q.GetRunDetailAsync(scope, runId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RunDetailDto
            {
                Run = new RunRecord
                {
                    RunId = runId,
                    GoldenManifestId = Guid.NewGuid(),
                    LegacyRunStatus = nameof(ArchitectureRunStatus.Committed),
                },
                GoldenManifest = new ManifestDocument
                {
                    ManifestId = Guid.NewGuid(),
                    ManifestHash = SealedManifestHashTestSupport.DefaultHash,
                },
            });

        IActionResult result = await sut.DownloadTerraformAdvisoryExport(runId, CancellationToken.None);

        ObjectResult blocked = result.Should().BeOfType<ObjectResult>().Subject;
        blocked.StatusCode.Should().Be(StatusCodes.Status409Conflict);
        Microsoft.AspNetCore.Mvc.ProblemDetails problem =
            blocked.Value.Should().BeOfType<Microsoft.AspNetCore.Mvc.ProblemDetails>().Subject;
        problem.Extensions["blockReasonCode"].Should().Be(CareerArtifactCompletenessValidator.SimulatorRehearsalCode);
        packaging.Verify(p => p.BuildTerraformAdvisoryPlaceholderExport(It.IsAny<Guid>()), Times.Never);
        audit.Verify(
            a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task CreateTerraformPr_returns_409_when_working_career_simulator_unlabeled()
    {
        Guid runId = Guid.NewGuid();
        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid()
        };

        Mock<IArtifactPackagingService> packaging = new();
        Mock<ITerraformGitHubPrService> terraformPr = new();

        ArtifactExportController sut = CreateController(
            out Mock<IAuthorityQueryService> authority,
            out Mock<IAuditService> audit,
            out _,
            scope,
            artifactPackagingService: packaging.Object,
            terraformGitHubPrService: terraformPr.Object,
            manifestHashService: SealedManifestHashTestSupport.CreateManifestHashService(),
            runDetailQueryService: CreateBlockedSimulatorRunDetails(runId));

        authority
            .Setup(q => q.GetRunDetailAsync(scope, runId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RunDetailDto
            {
                Run = new RunRecord
                {
                    RunId = runId,
                    GoldenManifestId = Guid.NewGuid(),
                    LegacyRunStatus = nameof(ArchitectureRunStatus.Committed),
                },
                GoldenManifest = new ManifestDocument
                {
                    ManifestId = Guid.NewGuid(),
                    ManifestHash = SealedManifestHashTestSupport.DefaultHash,
                },
            });

        IActionResult result = await sut.CreateTerraformPr(runId, CancellationToken.None);

        ObjectResult blocked = result.Should().BeOfType<ObjectResult>().Subject;
        blocked.StatusCode.Should().Be(StatusCodes.Status409Conflict);
        Microsoft.AspNetCore.Mvc.ProblemDetails problem =
            blocked.Value.Should().BeOfType<Microsoft.AspNetCore.Mvc.ProblemDetails>().Subject;
        problem.Extensions["blockReasonCode"].Should().Be(CareerArtifactCompletenessValidator.SimulatorRehearsalCode);
        packaging.Verify(p => p.BuildTerraformAdvisoryPlaceholderExport(It.IsAny<Guid>()), Times.Never);
        terraformPr.Verify(
            t => t.CreatePrAsync(It.IsAny<Guid>(), It.IsAny<byte[]>(), It.IsAny<CancellationToken>()),
            Times.Never);
        audit.Verify(
            a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task DownloadRunExport_returns_409_when_authority_lifecycle_not_complete()
    {
        Guid runId = Guid.NewGuid();
        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid()
        };

        ManifestDocument manifest = new() { ManifestId = Guid.NewGuid() };
        IManifestHashService manifestHashService = SealedManifestHashTestSupport.CreateManifestHashService();
        manifest.ManifestHash = manifestHashService.ComputeHash(manifest);

        Mock<IRunExportPackageBuilder> builder = new();

        ArtifactExportController sut = CreateController(
            out Mock<IAuthorityQueryService> authority,
            out Mock<IAuditService> audit,
            out _,
            scope,
            builder.Object,
            manifestHashService: manifestHashService);

        RunDetailDto runDetail = new()
        {
            Run = new RunRecord
            {
                RunId = runId,
                GoldenManifestId = manifest.ManifestId,
                LegacyRunStatus = nameof(ArchitectureRunStatus.ReadyForCommit),
            },
            GoldenManifest = manifest,
        };

        authority
            .Setup(q => q.GetRunDetailForManifestCompareAsync(scope, runId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(runDetail);

        authority
            .Setup(q => q.GetRunDetailAsync(
                scope,
                runId,
                It.IsAny<CancellationToken>(),
                It.IsAny<bool>()))
            .ReturnsAsync(runDetail);

        IActionResult result = await sut.DownloadRunExport(runId, ct: CancellationToken.None);

        result.Should().BeOfType<ObjectResult>().Which.StatusCode.Should().Be(StatusCodes.Status409Conflict);
        builder.Verify(
            b => b.BuildAsync(It.IsAny<ScopeContext>(), It.IsAny<Guid>(), It.IsAny<byte[]?>(), It.IsAny<RunExportPackageBuildOptions?>(), It.IsAny<CancellationToken>()),
            Times.Never);
        audit.Verify(
            a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task PushRunExportToBlob_returns_409_when_authority_lifecycle_not_complete()
    {
        Guid runId = Guid.NewGuid();
        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid()
        };

        ArtifactExportController sut = CreateController(
            out Mock<IAuthorityQueryService> authority,
            out Mock<IAuditService> audit,
            out Mock<IRunExportBlobPushOutboxRepository> outbox,
            scope);

        authority
            .Setup(q => q.GetRunDetailAsync(scope, runId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RunDetailDto
            {
                Run = new RunRecord
                {
                    RunId = runId,
                    GoldenManifestId = Guid.NewGuid(),
                    LegacyRunStatus = nameof(ArchitectureRunStatus.ReadyForCommit),
                },
                GoldenManifest = new ManifestDocument { ManifestId = Guid.NewGuid() },
            });

        IActionResult result = await sut.PushRunExportToBlob(
            runId,
            new RunExportBlobPushRequest { DestinationSasUrl = ValidDestination },
            CancellationToken.None);

        result.Should().BeOfType<ObjectResult>().Which.StatusCode.Should().Be(StatusCodes.Status409Conflict);
        outbox.Verify(
            o => o.EnqueueAsync(
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<Guid>(),
                It.IsAny<bool>(),
                It.IsAny<bool>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
        audit.Verify(
            a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task PushRunExportToBlob_returns_409_when_sealed_manifest_hash_missing()
    {
        Guid runId = Guid.NewGuid();
        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid()
        };

        ArtifactExportController sut = CreateController(
            out Mock<IAuthorityQueryService> authority,
            out Mock<IAuditService> audit,
            out Mock<IRunExportBlobPushOutboxRepository> outbox,
            scope,
            manifestHashService: SealedManifestHashTestSupport.CreateManifestHashService());

        authority
            .Setup(q => q.GetRunDetailAsync(scope, runId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RunDetailDto
            {
                Run = new RunRecord
                {
                    RunId = runId,
                    GoldenManifestId = Guid.NewGuid(),
                    LegacyRunStatus = nameof(ArchitectureRunStatus.Committed),
                },
                GoldenManifest = new ManifestDocument { ManifestId = Guid.NewGuid() },
            });

        IActionResult result = await sut.PushRunExportToBlob(
            runId,
            new RunExportBlobPushRequest { DestinationSasUrl = ValidDestination },
            CancellationToken.None);

        result.Should().BeOfType<ObjectResult>().Which.StatusCode.Should().Be(StatusCodes.Status409Conflict);
        outbox.Verify(
            o => o.EnqueueAsync(
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<Guid>(),
                It.IsAny<bool>(),
                It.IsAny<bool>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
        audit.Verify(
            a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task PushRunExportToBlob_returns_409_when_working_career_simulator_unlabeled()
    {
        Guid runId = Guid.NewGuid();
        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid()
        };

        ArtifactExportController sut = CreateController(
            out Mock<IAuthorityQueryService> authority,
            out Mock<IAuditService> audit,
            out Mock<IRunExportBlobPushOutboxRepository> outbox,
            scope,
            manifestHashService: SealedManifestHashTestSupport.CreateManifestHashService(),
            runDetailQueryService: CreateBlockedSimulatorRunDetails(runId));

        authority
            .Setup(q => q.GetRunDetailAsync(scope, runId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RunDetailDto
            {
                Run = new RunRecord
                {
                    RunId = runId,
                    GoldenManifestId = Guid.NewGuid(),
                    LegacyRunStatus = nameof(ArchitectureRunStatus.Committed),
                },
                GoldenManifest = new ManifestDocument
                {
                    ManifestId = Guid.NewGuid(),
                    ManifestHash = SealedManifestHashTestSupport.DefaultHash,
                },
            });

        IActionResult result = await sut.PushRunExportToBlob(
            runId,
            new RunExportBlobPushRequest { DestinationSasUrl = ValidDestination },
            CancellationToken.None);

        ObjectResult blocked = result.Should().BeOfType<ObjectResult>().Subject;
        blocked.StatusCode.Should().Be(StatusCodes.Status409Conflict);
        Microsoft.AspNetCore.Mvc.ProblemDetails problem =
            blocked.Value.Should().BeOfType<Microsoft.AspNetCore.Mvc.ProblemDetails>().Subject;
        problem.Extensions["blockReasonCode"].Should().Be(CareerArtifactCompletenessValidator.SimulatorRehearsalCode);
        outbox.Verify(
            o => o.EnqueueAsync(
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<Guid>(),
                It.IsAny<bool>(),
                It.IsAny<bool>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
        audit.Verify(
            a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task DownloadRunExport_skips_mermaid_work_when_authority_lifecycle_not_complete()
    {
        Guid runId = Guid.NewGuid();
        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid()
        };

        ManifestDocument manifest = new() { ManifestId = Guid.NewGuid() };
        IManifestHashService manifestHashService = SealedManifestHashTestSupport.CreateManifestHashService();
        manifest.ManifestHash = manifestHashService.ComputeHash(manifest);

        RunDetailDto runDetail = new()
        {
            Run = new RunRecord
            {
                RunId = runId,
                GoldenManifestId = manifest.ManifestId,
                LegacyRunStatus = nameof(ArchitectureRunStatus.ReadyForCommit),
            },
            GoldenManifest = manifest,
        };

        Mock<IArtifactQueryService> artifacts = new(MockBehavior.Strict);

        Mock<IRunExportPackageBuilder> builder = new(MockBehavior.Strict);

        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ArchLucid:MermaidCli:Enabled"] = "true",
                ["ArchLucid:Governance:PreCommitGateEnabled"] = "true",
                ["ArchLucid:AgentOutput:QualityGate:Mode"] = "WarnOnly",
                ["AgentExecution:Mode"] = "Simulator",
            })
            .Build();

        ArtifactExportController sut = CreateController(
            out Mock<IAuthorityQueryService> authority,
            out _,
            out _,
            scope,
            builder.Object,
            manifestHashService: manifestHashService,
            configuration: configuration,
            artifactQueryService: artifacts.Object);

        authority
            .Setup(q => q.GetRunDetailForManifestCompareAsync(scope, runId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(runDetail);
        authority
            .Setup(q => q.GetRunDetailAsync(scope, runId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(runDetail);

        IActionResult result = await sut.DownloadRunExport(runId, ct: CancellationToken.None);

        result.Should().BeOfType<ObjectResult>().Which.StatusCode.Should().Be(StatusCodes.Status409Conflict);
        artifacts.Verify(
            q => q.GetArtifactsByManifestIdAsync(It.IsAny<ScopeContext>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
        builder.Verify(
            b => b.BuildAsync(It.IsAny<ScopeContext>(), It.IsAny<Guid>(), It.IsAny<byte[]?>(), It.IsAny<RunExportPackageBuildOptions?>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ListArtifactsForRun_returns_409_when_working_career_simulator_unlabeled()
    {
        Guid runId = Guid.NewGuid();
        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid()
        };

        Mock<IArtifactQueryService> artifacts = new();

        ArtifactExportController sut = CreateController(
            out _,
            out Mock<IAuditService> audit,
            out _,
            scope,
            runDetailQueryService: CreateBlockedSimulatorRunDetails(runId),
            artifactQueryService: artifacts.Object);

        IActionResult result = await sut.ListArtifactsForRun(runId, CancellationToken.None);

        ObjectResult blocked = result.Should().BeOfType<ObjectResult>().Subject;
        blocked.StatusCode.Should().Be(StatusCodes.Status409Conflict);
        Microsoft.AspNetCore.Mvc.ProblemDetails problem =
            blocked.Value.Should().BeOfType<Microsoft.AspNetCore.Mvc.ProblemDetails>().Subject;
        problem.Extensions["blockReasonCode"].Should().Be(CareerArtifactCompletenessValidator.SimulatorRehearsalCode);
        artifacts.Verify(
            q => q.ListArtifactsByManifestIdAsync(It.IsAny<ScopeContext>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
        audit.Verify(
            a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task DownloadBundleForRun_returns_409_when_working_career_simulator_unlabeled()
    {
        Guid runId = Guid.NewGuid();
        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid()
        };

        Mock<IArtifactPackagingService> packaging = new();

        ArtifactExportController sut = CreateController(
            out _,
            out Mock<IAuditService> audit,
            out _,
            scope,
            runDetailQueryService: CreateBlockedSimulatorRunDetails(runId),
            artifactPackagingService: packaging.Object);

        IActionResult result = await sut.DownloadBundleForRun(runId, CancellationToken.None);

        result.Should().BeOfType<ObjectResult>().Which.StatusCode.Should().Be(StatusCodes.Status409Conflict);
        packaging.Verify(
            p => p.BuildBundlePackage(It.IsAny<Guid>(), It.IsAny<IReadOnlyList<SynthesizedArtifact>>()),
            Times.Never);
        audit.Verify(
            a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task DownloadRunExport_returns_409_when_working_career_simulator_unlabeled()
    {
        Guid runId = Guid.NewGuid();
        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid()
        };

        Mock<IRunExportPackageBuilder> builder = new();
        builder
            .Setup(b => b.BuildAsync(scope, runId, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(RunExportPackageResult.Success(
                [0x50, 0x4b],
                "application/zip",
                "export.zip",
                Guid.NewGuid()));

        ArtifactExportController sut = CreateController(
            out _,
            out Mock<IAuditService> audit,
            out _,
            scope,
            builder.Object,
            runDetailQueryService: CreateBlockedSimulatorRunDetails(runId));

        IActionResult result = await sut.DownloadRunExport(runId, ct: CancellationToken.None);

        ObjectResult blocked = result.Should().BeOfType<ObjectResult>().Subject;
        blocked.StatusCode.Should().Be(StatusCodes.Status409Conflict);
        Microsoft.AspNetCore.Mvc.ProblemDetails problem =
            blocked.Value.Should().BeOfType<Microsoft.AspNetCore.Mvc.ProblemDetails>().Subject;
        problem.Extensions["blockReasonCode"].Should().Be(CareerArtifactCompletenessValidator.SimulatorRehearsalCode);
        builder.Verify(
            b => b.BuildAsync(It.IsAny<ScopeContext>(), It.IsAny<Guid>(), It.IsAny<byte[]?>(), It.IsAny<RunExportPackageBuildOptions?>(), It.IsAny<CancellationToken>()),
            Times.Never);
        audit.Verify(
            a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task PushRunExportToBlob_returns_400_when_fnd147_annex_requested_without_owner_config()
    {
        Guid runId = Guid.NewGuid();
        ArtifactExportController sut = CreateController(
            out _,
            out _,
            out Mock<IRunExportBlobPushOutboxRepository> outbox,
            manifestHashService: SealedManifestHashTestSupport.CreateManifestHashService());

        IActionResult result = await sut.PushRunExportToBlob(
            runId,
            new RunExportBlobPushRequest
            {
                DestinationSasUrl = ValidDestination,
                IncludeFnd147SecondOrderOfflineExport = true,
                ReleaseSha = new string('a', 40),
            },
            CancellationToken.None);

        BadRequestObjectResult badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
        outbox.Verify(
            o => o.EnqueueAsync(
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<Guid>(),
                It.IsAny<bool>(),
                It.IsAny<bool>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task PushRunExportToBlob_returns_400_when_fnd149_annex_requested_without_owner_config()
    {
        Guid runId = Guid.NewGuid();
        ArtifactExportController sut = CreateController(
            out _,
            out _,
            out Mock<IRunExportBlobPushOutboxRepository> outbox,
            manifestHashService: SealedManifestHashTestSupport.CreateManifestHashService());

        IActionResult result = await sut.PushRunExportToBlob(
            runId,
            new RunExportBlobPushRequest
            {
                DestinationSasUrl = ValidDestination,
                IncludeFnd149PortfolioCompareOfflineExport = true,
                ReleaseSha = new string('a', 40),
            },
            CancellationToken.None);

        BadRequestObjectResult badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
        outbox.Verify(
            o => o.EnqueueAsync(
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<Guid>(),
                It.IsAny<bool>(),
                It.IsAny<bool>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task PushRunExportToBlob_enqueues_and_returns_202_when_run_is_exportable()
    {
        Guid runId = Guid.NewGuid();
        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid()
        };

        ArtifactExportController sut = CreateController(
            out Mock<IAuthorityQueryService> authority,
            out Mock<IAuditService> audit,
            out Mock<IRunExportBlobPushOutboxRepository> outbox,
            scope,
            manifestHashService: SealedManifestHashTestSupport.CreateManifestHashService());

        authority
            .Setup(q => q.GetRunDetailAsync(scope, runId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RunDetailDto
            {
                Run = new RunRecord
                {
                    RunId = runId,
                    GoldenManifestId = Guid.NewGuid(),
                    LegacyRunStatus = nameof(ArchitectureRunStatus.Committed),
                },
                GoldenManifest = new ManifestDocument
                {
                    ManifestId = Guid.NewGuid(),
                    ManifestHash = SealedManifestHashTestSupport.DefaultHash,
                },
            });

        IActionResult result = await sut.PushRunExportToBlob(
            runId,
            new RunExportBlobPushRequest { DestinationSasUrl = ValidDestination },
            CancellationToken.None);

        result.Should().BeOfType<AcceptedResult>();
        outbox.Verify(
            o => o.EnqueueAsync(
                runId,
                scope.TenantId,
                scope.WorkspaceId,
                scope.ProjectId,
                ValidDestination,
                "jwt:" + RequesterObjectId,
                RequesterId,
                false,
                false,
                null,
                null,
                It.IsAny<CancellationToken>()),
            Times.Once);
        audit.Verify(
            a => a.LogAsync(
                It.Is<AuditEvent>(e => e.EventType == AuditEventTypes.RunExportBlobPushQueued && e.RunId == runId),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Same_run_export_link_is_denied_after_its_share_is_revoked()
    {
        Guid runId = Guid.NewGuid();
        Guid architectureId = Guid.NewGuid();
        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid(),
        };
        const string actorId = "jwt:" + RequesterObjectId;

        Mock<IActorContext> actor = new();
        actor.Setup(a => a.GetActorId()).Returns(actorId);
        Mock<ArchLucid.Persistence.Interfaces.IRunRepository> runs = new(MockBehavior.Strict);
        runs.Setup(r => r.GetByIdAsync(scope, runId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RunRecord { RunId = runId, ArchitectureId = architectureId });
        Mock<IArchitectureIdentityRepository> identities = new(MockBehavior.Strict);
        identities.Setup(r => r.GetByIdAsync(scope, architectureId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ArchitectureIdentityRecord { ArchitectureId = architectureId, RestrictToShares = true });
        Mock<IArchitectureShareRepository> shares = new(MockBehavior.Strict);
        ArchitectureShareRecord? share = new()
        {
            ArchitectureId = architectureId, ActorOid = actorId, Role = ArchitectureShareRoles.View,
        };
        shares.Setup(r => r.TryGetAsync(scope, architectureId, actorId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => share);
        var gate = new ArchitectureShareAccessGate(
            new ArchitectureShareAccessService(identities.Object, shares.Object), actor.Object, runs.Object);
        Mock<IRunExportPackageBuilder> builder = new(MockBehavior.Strict);
        builder.Setup(b => b.BuildAsync(scope, runId, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(RunExportPackageResult.Success([0x50, 0x4b], "application/zip", "export.zip", Guid.NewGuid()));
        ArtifactExportController sut = CreateController(out _, out Mock<IAuditService> audit, out _,
            scope, builder.Object, architectureShareAccessGate: gate);
        sut.HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim("oid", RequesterObjectId), new Claim(ClaimTypes.Role, ArchLucidRoles.Reader)], "Test"));

        Assert.IsType<FileContentResult>(await sut.DownloadRunExport(runId, ct: CancellationToken.None));
        share = null;
        var denied = Assert.IsAssignableFrom<ObjectResult>(await sut.DownloadRunExport(runId, ct: CancellationToken.None));

        Assert.Equal(StatusCodes.Status404NotFound, denied.StatusCode);
        shares.Verify(r => r.TryGetAsync(scope, architectureId, actorId, It.IsAny<CancellationToken>()), Times.AtLeastOnce());
        builder.Verify(b => b.BuildAsync(scope, runId, null, null, It.IsAny<CancellationToken>()), Times.Once);
        audit.Verify(a => a.LogAsync(It.Is<AuditEvent>(e => e.EventType == AuditEventTypes.RunExported && e.RunId == runId),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DownloadRunExport_returns_400_when_fnd149_annex_requested_without_owner_config()
    {
        Guid runId = Guid.NewGuid();
        ArtifactExportController sut = CreateController(
            out Mock<IAuthorityQueryService> authority,
            out _,
            out _,
            manifestHashService: SealedManifestHashTestSupport.CreateManifestHashService());

        authority
            .Setup(q => q.GetRunDetailForExportAsync(It.IsAny<ScopeContext>(), runId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RunDetailDto
            {
                Run = new RunRecord
                {
                    RunId = runId,
                    GoldenManifestId = Guid.NewGuid(),
                    LegacyRunStatus = nameof(ArchitectureRunStatus.Committed),
                },
                FindingCoverageSummary = new RunFindingCoverageSummary { EnginesSucceeded = 50 },
            });

        IActionResult result = await sut.DownloadRunExport(
            runId,
            includeFnd149PortfolioCompareOfflineExport: true,
            releaseSha: new string('d', 40),
            ct: CancellationToken.None);

        BadRequestObjectResult badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
    }

    [Fact]
    public async Task DownloadRunExport_passes_fnd149_annex_build_options_when_owner_config_enabled()
    {
        Guid runId = Guid.NewGuid();
        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid()
        };
        string releaseSha = new('e', 40);

        Mock<IRunExportPackageBuilder> builder = new();
        builder
            .Setup(b => b.BuildAsync(
                scope,
                runId,
                null,
                It.Is<RunExportPackageBuildOptions>(o =>
                    o.IncludeFnd149PortfolioCompareOfflineExport
                    && o.ReleaseSha == releaseSha),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(RunExportPackageResult.Success(
                [0x50, 0x4b],
                "application/zip",
                "export.zip",
                Guid.NewGuid()));

        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ArchLucid:MermaidCli:Enabled"] = "false",
                ["ArchLucid:Governance:PreCommitGateEnabled"] = "true",
                ["ArchLucid:AgentOutput:QualityGate:Mode"] = "WarnOnly",
                ["AgentExecution:Mode"] = "Simulator",
                [RunExportAssuranceAnnexKeys.AllowFnd149PortfolioCompareOfflineExport] = "true",
            })
            .Build();

        ArtifactExportController sut = CreateController(
            out _,
            out Mock<IAuditService> audit,
            out _,
            scope,
            builder.Object,
            manifestHashService: SealedManifestHashTestSupport.CreateManifestHashService(),
            configuration: configuration);

        IActionResult result = await sut.DownloadRunExport(
            runId,
            includeFnd149PortfolioCompareOfflineExport: true,
            releaseSha: releaseSha,
            ct: CancellationToken.None);

        result.Should().BeOfType<FileContentResult>();
        builder.VerifyAll();
        audit.Verify(
            a => a.LogAsync(
                It.Is<AuditEvent>(e => e.EventType == AuditEventTypes.RunExported && e.RunId == runId),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task DownloadRunExport_emits_RunExported_and_returns_zip()
    {
        Guid runId = Guid.NewGuid();
        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid()
        };

        Mock<IRunExportPackageBuilder> builder = new();
        builder
            .Setup(b => b.BuildAsync(scope, runId, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(RunExportPackageResult.Success(
                [0x50, 0x4b],
                "application/zip",
                "export.zip",
                Guid.NewGuid()));

        ArtifactExportController sut = CreateController(
            out _,
            out Mock<IAuditService> audit,
            out _,
            scope,
            builder.Object);

        IActionResult result = await sut.DownloadRunExport(runId, ct: CancellationToken.None);

        FileContentResult file = result.Should().BeOfType<FileContentResult>().Subject;
        file.ContentType.Should().Be("application/zip");
        file.FileContents.Should().Equal([0x50, 0x4b]);
        audit.Verify(
            a => a.LogAsync(
                It.Is<AuditEvent>(e => e.EventType == AuditEventTypes.RunExported && e.RunId == runId),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task VerifyRunExportLineage_returns_404_when_run_missing()
    {
        Guid runId = Guid.NewGuid();
        Mock<IRunExportLineageVerifier> verifier = new();
        verifier
            .Setup(v => v.VerifyAsync(It.IsAny<ScopeContext>(), runId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((RunExportLineageVerificationResult?)null);

        ArtifactExportController sut = CreateController(
            out _,
            out _,
            out _,
            runExportLineageVerifier: verifier.Object);

        IActionResult result = await sut.VerifyRunExportLineage(runId, CancellationToken.None);

        result.Should().BeOfType<ObjectResult>().Which.StatusCode.Should().Be(StatusCodes.Status404NotFound);
    }

    [Fact]
    public async Task VerifyRunExportLineage_returns_200_with_status_body()
    {
        Guid runId = Guid.NewGuid();
        RunExportLineageVerificationResult verification = new()
        {
            Status = RunExportLineageVerificationStatus.Match,
            RunId = runId,
            ManifestId = Guid.NewGuid(),
            CommittedHash = "ABC",
            RecomputedHash = "ABC"
        };

        Mock<IRunExportLineageVerifier> verifier = new();
        verifier
            .Setup(v => v.VerifyAsync(It.IsAny<ScopeContext>(), runId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(verification);

        ArtifactExportController sut = CreateController(
            out _,
            out _,
            out _,
            runExportLineageVerifier: verifier.Object);

        IActionResult result = await sut.VerifyRunExportLineage(runId, CancellationToken.None);

        OkObjectResult ok = result.Should().BeOfType<OkObjectResult>().Subject;
        RunExportLineageVerificationResponse body = ok.Value.Should().BeOfType<RunExportLineageVerificationResponse>().Subject;
        body.Status.Should().Be("Match");
        body.CommittedManifestHash.Should().Be("ABC");
    }

    private static Mock<IRunDetailQueryService> CreateBlockedSimulatorRunDetails(Guid runId)
    {
        Mock<IRunDetailQueryService> runDetails = new();

        runDetails
            .Setup(s => s.GetRunDetailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ArchitectureRunDetail
            {
                Run = new ArchitectureRun
                {
                    RunId = runId.ToString("N"),
                    Status = ArchitectureRunStatus.Committed,
                    StructuralExecutionMode = StructuralExecutionMode.Simulator,
                    WorkingCareerRehearsalDoor = WorkingCareerRehearsalDoorValues.Career,
                },
            });

        return runDetails;
    }

    private static ArtifactExportController CreateController(
        out Mock<IAuthorityQueryService> authority,
        out Mock<IAuditService> audit,
        out Mock<IRunExportBlobPushOutboxRepository> outbox,
        ScopeContext? scope = null,
        IRunExportPackageBuilder? runExportPackageBuilder = null,
        IRunExportLineageVerifier? runExportLineageVerifier = null,
        IArtifactPackagingService? artifactPackagingService = null,
        ITerraformGitHubPrService? terraformGitHubPrService = null,
        IManifestHashService? manifestHashService = null,
        Mock<IRunDetailQueryService>? runDetailQueryService = null,
        IConfiguration? configuration = null,
        IArtifactQueryService? artifactQueryService = null,
        IDiagramImageRenderer? diagramImageRenderer = null,
        IArchitectureShareAccessGate? architectureShareAccessGate = null,
        IRunExportBlobPushAuthorization? blobPushAuthorization = null)
    {
        authority = new Mock<IAuthorityQueryService>();
        audit = new Mock<IAuditService>();
        outbox = new Mock<IRunExportBlobPushOutboxRepository>();
        runExportPackageBuilder ??= Mock.Of<IRunExportPackageBuilder>();
        Mock<IScopeContextProvider> scopeProvider = new();
        scopeProvider.Setup(p => p.GetCurrentScope()).Returns(scope ?? new ScopeContext
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid()
        });
        audit.Setup(a => a.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        outbox
            .Setup(o => o.EnqueueAsync(
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<Guid>(),
                It.IsAny<bool>(),
                It.IsAny<bool>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        configuration ??= new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ArchLucid:MermaidCli:Enabled"] = "false",
                ["ArchLucid:Governance:PreCommitGateEnabled"] = "true",
                ["ArchLucid:AgentOutput:QualityGate:Mode"] = "WarnOnly",
                ["AgentExecution:Mode"] = "Simulator",
            })
            .Build();

        Mock<IAuthorityQueryService> authorityForExport = authority;
        authorityForExport
            .Setup(s => s.GetRunDetailForExportAsync(It.IsAny<ScopeContext>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RunDetailDto
            {
                Run = new RunRecord { RunId = Guid.NewGuid() },
                FindingCoverageSummary = new RunFindingCoverageSummary { EnginesSucceeded = 50 },
            });

        authorityForExport
            .Setup(s => s.GetRunDetailAsync(
                It.IsAny<ScopeContext>(),
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>(),
                It.IsAny<bool>()))
            .ReturnsAsync((ScopeContext _, Guid runId, CancellationToken _, bool _) =>
            {
                Guid manifestId = Guid.NewGuid();

                return new RunDetailDto
                {
                    Run = new RunRecord
                    {
                        RunId = runId,
                        GoldenManifestId = manifestId,
                        LegacyRunStatus = nameof(ArchitectureRunStatus.Committed),
                    },
                    GoldenManifest = new ManifestDocument
                    {
                        ManifestId = manifestId,
                        RunId = runId,
                        ManifestHash = SealedManifestHashTestSupport.DefaultHash,
                    },
                };
            });

        Mock<IRunExportBlobPushAuthorization> defaultAuthorization = new();
        defaultAuthorization.Setup(a => a.AuthorizeAsync(
                It.IsAny<ScopeContext>(), It.IsAny<Guid>(), "jwt:" + RequesterObjectId, null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(RequesterId);

        ArtifactExportController controller = new(
            artifactQueryService ?? Mock.Of<IArtifactQueryService>(),
            authority.Object,
            artifactPackagingService ?? Mock.Of<IArtifactPackagingService>(),
            scopeProvider.Object,
            audit.Object,
            diagramImageRenderer ?? Mock.Of<IDiagramImageRenderer>(),
            configuration,
            terraformGitHubPrService ?? Mock.Of<ITerraformGitHubPrService>(),
            runExportPackageBuilder,
            outbox.Object,
            runExportLineageVerifier ?? Mock.Of<IRunExportLineageVerifier>(),
            Mock.Of<ArchLucid.Application.Exports.IDecisionReceiptService>(),
            manifestHashService ?? Mock.Of<IManifestHashService>(),
            Mock.Of<IBrandedDiagramExportService>(),
            Mock.Of<IFindingVerificationReportQueryService>(),
            architectureShareAccessGate ?? Mock.Of<IArchitectureShareAccessGate>(),
            runDetailQueryService?.Object ?? Mock.Of<IRunDetailQueryService>(),
            Mock.Of<IGraphSnapshotRepository>(),
            CreateEmptyAgentExecutionTraceRepository(),
            Mock.Of<ArchLucid.Persistence.Interfaces.IRunRepository>(),
            Mock.Of<IArchitectureInventoryBindingRepository>(),
            blobPushAuthorization ?? defaultAuthorization.Object);

        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("oid", RequesterObjectId)], "Test"))
            }
        };

        return controller;
    }

    private static IAgentExecutionTraceRepository CreateEmptyAgentExecutionTraceRepository()
    {
        Mock<IAgentExecutionTraceRepository> traces = new();
        traces
            .Setup(r => r.GetByRunIdAsync(
                It.IsAny<ScopeContext>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        return traces.Object;
    }
}
