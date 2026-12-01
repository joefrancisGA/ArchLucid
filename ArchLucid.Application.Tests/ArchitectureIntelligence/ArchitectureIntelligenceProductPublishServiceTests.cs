using System.Text.Json;
using ArchLucid.Application.Architecture;
using ArchLucid.Application.ArchitectureIntelligence;
using ArchLucid.Application.Findings;
using ArchLucid.Application.Common;
using ArchLucid.Application.InfraEvidence;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Advisory.Workflow;
using ArchLucid.Contracts.ArchitectureIntelligence;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;
using FluentAssertions;
using Moq;
using Microsoft.Extensions.DependencyInjection;
using System.Data;

namespace ArchLucid.Application.Tests.ArchitectureIntelligence;

[Trait("Category", "Unit")]
public sealed class ArchitectureIntelligenceProductPublishServiceTests
{
    [Theory]
    [InlineData("public-network-tag")]
    [InlineData("public-network-title")]
    [InlineData("public-network-rationale")]
    [InlineData("storage-tls-tag")]
    [InlineData("storage-tls-title")]
    [InlineData("storage-tls-rationale")]
    public void Unlinked_authority_omits_inventory_claims_even_with_carried_over_proof(string shape)
    {
        Guid resourceId = Guid.NewGuid();
        Finding finding = new() { Title = "Batch workers share a capacity pool", Rationale = "The design shows one pool." };
        switch (shape)
        {
            case "public-network-tag":
                finding.Properties[ScopedPublicNetworkAccessVerifier.ResourceProperty] = resourceId.ToString("D");
                break;
            case "public-network-title":
                finding.Title = ScopedPublicNetworkAccessVerifier.Title(resourceId);
                break;
            case "public-network-rationale":
                finding.Rationale = ScopedPublicNetworkAccessVerifier.Rationale;
                break;
            case "storage-tls-tag":
                finding.Properties[ScopedPublicNetworkAccessVerifier.StorageTlsResourceProperty] = resourceId.ToString("D");
                break;
            case "storage-tls-title":
                finding.Title = ScopedPublicNetworkAccessVerifier.StorageTlsTitle(resourceId);
                break;
            case "storage-tls-rationale":
                finding.Rationale = ScopedPublicNetworkAccessVerifier.StorageTlsRationale;
                break;
        }

        AddStaleVerificationMarkers(finding);
        Assert.Empty(ArchitectureIntelligenceProductPublishService.FilterForUnlinkedAuthorityRun([finding]));
    }

    [Fact]
    public void Unlinked_authority_keeps_ordinary_findings_without_carried_over_inventory_proof()
    {
        Finding ordinary = new() { Title = "Batch workers share a capacity pool", Rationale = "The design shows one pool." };
        ordinary.Properties["ordinary-evidence"] = "design source";
        AddStaleVerificationMarkers(ordinary);

        Finding retained = Assert.Single(ArchitectureIntelligenceProductPublishService.FilterForUnlinkedAuthorityRun([ordinary]));

        Assert.Same(ordinary, retained);
        Assert.Equal("design source", Assert.Single(retained.Properties).Value);
    }

    private static void AddStaleVerificationMarkers(Finding finding)
    {
        finding.Properties[ArchitectureIntelligenceProductPublishService.InventoryVerificationProperty] = "prior verification";
        finding.Properties[ArchitectureIntelligenceProductPublishService.StorageTlsVerificationProperty] = "prior verification";
        finding.Properties[ScopedPublicNetworkAccessVerifier.CapturedUtcProperty] = "2026-01-01T00:00:00Z";
        finding.Properties[ScopedPublicNetworkAccessVerifier.SnapshotProperty] = Guid.NewGuid().ToString("D");
        finding.Properties[ScopedPublicNetworkAccessVerifier.StorageTlsSnapshotProperty] = Guid.NewGuid().ToString("D");
    }

    [Fact]
    public void Unlinked_authority_publication_drops_inventory_claims_and_clears_unearned_verification()
    {
        Finding ordinary = new() { Title = "Check application restart policy" };
        Finding publicAccess = new()
        {
            Title = "Public network access is disabled",
            Properties = new() { [ScopedPublicNetworkAccessVerifier.ResourceProperty] = Guid.NewGuid().ToString("D") },
        };
        Finding taggedTls = new()
        {
            Title = "Storage transport configuration",
            Properties = new() { [ScopedPublicNetworkAccessVerifier.StorageTlsResourceProperty] = Guid.NewGuid().ToString("D") },
        };
        Finding titleTls = new() { Title = "Storage is configured with minimum TLS 1.2" };
        Finding rationaleTls = new() { Title = "Storage analysis", Rationale = "The minimum TLS version is 1.2." };
        Finding[] inputs = [ordinary, publicAccess, taggedTls, titleTls, rationaleTls];
        foreach (Finding input in inputs)
        {
            input.Properties[ArchitectureIntelligenceProductPublishService.InventoryVerificationProperty] = "stale";
            input.Properties[ArchitectureIntelligenceProductPublishService.StorageTlsVerificationProperty] = "stale";
        }

        Assert.Same(ordinary, Assert.Single(ArchitectureIntelligenceProductPublishService.FilterForUnlinkedAuthorityRun(inputs)));
        foreach (Finding input in inputs)
        {
            Assert.DoesNotContain(ArchitectureIntelligenceProductPublishService.InventoryVerificationProperty, input.Properties.Keys);
            Assert.DoesNotContain(ArchitectureIntelligenceProductPublishService.StorageTlsVerificationProperty, input.Properties.Keys);
        }
    }

    [Fact]
    public void Historical_specialist_row_without_receipt_is_not_decision_grade_for_export()
    {
        Finding historical = new()
        {
            FindingId = "old-review",
            FindingType = "ArchitectureIntelligence.SpecialistReview",
            Classification = FindingClassification.DecisionGradeFinding,
            Properties = new() { ["architectureIntelligence.evidenceSupportTier"] = "IntegrityVerified" },
        };
        Finding ruleBased = new()
        {
            FindingId = "rule-observation",
            FindingType = "RuleBased",
            Classification = FindingClassification.DecisionGradeFinding,
        };

        DecisionGradeFindingExportFilter.IsDecisionGradeForExport(historical).Should().BeFalse();
        DecisionGradeFindingExportFilter.IsDecisionGradeForExport(ruleBased).Should().BeTrue();
    }

    [Fact]
    public async Task PublishAsync_keeps_proposed_recommendations_without_saving_unverified_facts()
    {
        RecordingFindingsRepository findings = new();
        RecordingRecommendationRepository recommendations = new();
        ServiceCollection services = new();
        services.AddSingleton<IFindingsSnapshotRepository>(findings);
        services.AddSingleton<IRecommendationRepository>(recommendations);
        await using ServiceProvider provider = services.BuildServiceProvider();

        ArchitectureIntelligenceProductPublishService sut = new(provider);
        ClosedLoopReasoningResult result = new()
        {
            ProductFindings =
            [
                new Finding
                {
                    FindingId = "f1",
                    Title = "Gap",
                    FindingType = "ArchitectureIntelligence.SpecialistReview",
                    Category = "ArchitectureIntelligence",
                    EngineType = "ArchitectureIntelligence",
                    Severity = FindingSeverity.Error,
                },
            ],
            ProductRecommendations =
            [
                new RecommendationRecord
                {
                    RecommendationId = Guid.NewGuid(),
                    TenantId = Guid.NewGuid(),
                    WorkspaceId = Guid.NewGuid(),
                    ProjectId = Guid.NewGuid(),
                    RunId = Guid.NewGuid(),
                    Title = "Add trust boundary",
                    Status = RecommendationStatus.Proposed,
                    CreatedUtc = DateTime.UtcNow,
                    LastUpdatedUtc = DateTime.UtcNow,
                },
            ],
        };

        ArchitectureIntelligencePublishResult publish = await sut.PublishAsync(
            result,
            tenantId: Guid.NewGuid().ToString("D"),
            workspaceId: Guid.NewGuid().ToString("D"),
            projectId: Guid.NewGuid().ToString("D"),
            runId: Guid.NewGuid().ToString("D"));

        publish.Published.Should().BeTrue();
        findings.Saved.Should().BeEmpty();
        result.ProductFindings.Should().BeEmpty();
        recommendations.Upserted.Should().ContainSingle();
    }

    [Fact]
    public async Task PublishAsync_skips_when_publish_blocked()
    {
        ServiceCollection services = new();
        await using ServiceProvider provider = services.BuildServiceProvider();
        ArchitectureIntelligenceProductPublishService sut = new(provider);

        ArchitectureIntelligencePublishResult publish = await sut.PublishAsync(
            new ClosedLoopReasoningResult { PublishBlocked = true },
            tenantId: "t",
            workspaceId: "w",
            projectId: "p",
            runId: "r");

        publish.Published.Should().BeFalse();
        publish.SkipReason.Should().Contain("blocked");
    }

    [Theory]
    [InlineData("Disabled", false, false, false, false, PublicNetworkAccessVerificationOutcome.Verified, true)]
    [InlineData("Enabled", false, false, false, false, PublicNetworkAccessVerificationOutcome.Contradicted, false)]
    [InlineData("Disabled", true, false, false, false, PublicNetworkAccessVerificationOutcome.Unverified, false)]
    [InlineData("Disabled", false, true, false, false, PublicNetworkAccessVerificationOutcome.Unverified, false)]
    [InlineData("Disabled", false, false, true, false, PublicNetworkAccessVerificationOutcome.Verified, false)]
    [InlineData(null, false, false, false, false, PublicNetworkAccessVerificationOutcome.Unverified, false)]
    [InlineData("Disabled", false, false, false, true, PublicNetworkAccessVerificationOutcome.Verified, false)]
    public async Task Scoped_inventory_controls_the_gate_and_persisted_finding(
        string? value, bool stale, bool foreign, bool cacheHit, bool revokeShare,
        PublicNetworkAccessVerificationOutcome expected, bool shouldPublish)
    {
        ScopeContext scope = new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        Guid architectureId = Guid.NewGuid(), runId = Guid.NewGuid(), snapshotId = Guid.NewGuid();
        Guid assetId = Guid.NewGuid(), rowId = Guid.NewGuid();
        Mock<IScopeContextProvider> scopes = new();
        scopes.Setup(x => x.GetCurrentScope()).Returns(scope);
        Mock<IActorContext> actor = new();
        actor.Setup(x => x.GetActorId()).Returns("reviewer");
        Mock<IRunRepository> runs = new();
        runs.Setup(x => x.GetByIdAsync(It.IsAny<ScopeContext>(), runId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RunRecord { RunId = runId, ArchitectureId = architectureId,
                TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId, ScopeProjectId = scope.ProjectId });
        Mock<IArchitectureShareAccessService> shares = new();
        shares.Setup(x => x.EvaluateAsync(It.IsAny<ScopeContext>(), architectureId, "reviewer",
                true, false, false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ArchitectureShareAccessEvaluation { ArchitectureFound = true, CanRead = true });
        Mock<IArchitectureInventoryBindingService> bindings = new();
        bindings.Setup(x => x.TryGetBindingAsync(It.IsAny<ScopeContext>(), architectureId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ArchitectureInventoryBindingResponse { ArchitectureId = architectureId,
                IsBound = true, SnapshotId = snapshotId });
        Mock<IAzureInventorySnapshotRepository> snapshots = new();
        snapshots.Setup(x => x.TryGetBySnapshotIdAsync(It.IsAny<ScopeContext>(), snapshotId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AzureInventorySnapshotRecord { SnapshotId = snapshotId, TenantId = scope.TenantId,
                WorkspaceId = scope.WorkspaceId, ProjectId = foreign ? Guid.NewGuid() : scope.ProjectId,
                CaptureStatus = AzureInventoryCaptureStatus.Succeeded, CapturedUtc = DateTime.UtcNow.AddHours(stale ? -25 : -1) });
        IReadOnlyList<AzureInventoryResourceRecord> resources =
            [new() { SnapshotId = snapshotId, TenantId = scope.TenantId, ResourceRowId = rowId, CloudResourceId = assetId }];
        IReadOnlyList<AzureInventoryResourcePropertyReadModel> properties =
            [new() { ResourceRowId = rowId, PropertyKey = "properties.publicNetworkAccess", PropertyValue = value }];
        snapshots.Setup(x => x.ListResourcesAndPropertiesByCloudResourceIdsAsync(
                It.IsAny<ScopeContext>(), snapshotId, It.Is<IReadOnlyList<Guid>>(ids => ids.Count == 1 && ids[0] == assetId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((resources, properties));
        var verifier = new ScopedPublicNetworkAccessVerifier(scopes.Object, actor.Object, runs.Object,
            shares.Object, bindings.Object, snapshots.Object);

        string tenant = scope.TenantId.ToString("D"), workspace = scope.WorkspaceId.ToString("D");
        string project = scope.ProjectId.ToString("D"), run = runId.ToString("D");
        var observation = await verifier.VerifyAsync(tenant, workspace, project, run, assetId, default);
        observation.Outcome.Should().Be(expected);

        if (revokeShare)
        {
            shares.Setup(x => x.EvaluateAsync(It.IsAny<ScopeContext>(), architectureId, "reviewer",
                    true, false, false, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ArchitectureShareAccessEvaluation { ArchitectureFound = true, CanRead = false });
        }

        SpecialistReviewFinding candidate = new()
        {
            FindingId = "asset-claim", Title = "The resource cannot be reached publicly.",
            PublicNetworkAccessDisabledResourceId = assetId, Confidence = 1,
        };
        EvidenceValidationResult validation = new()
        {
            FindingId = candidate.FindingId, OverallPassedIntegrity = true,
            SemanticAssessment = SemanticSupportAssessment.Supports, PublicNetworkAccess = observation,
        };
        var decision = new TrustPublishGate().Decide([candidate], [], [validation], []);
        decision.PublishableFindings.Should().HaveCount(expected == PublicNetworkAccessVerificationOutcome.Verified ? 1 : 0);

        // Exercise publication with a previously prepared product finding, even when the current record contradicts it.
        var priorProof = new EvidenceValidationResult { FindingId = candidate.FindingId,
            PublicNetworkAccess = new(assetId, PublicNetworkAccessVerificationOutcome.Verified, snapshotId, DateTime.UtcNow) };
        ClosedLoopReasoningResult result = new()
        {
            CacheHit = cacheHit,
            ProductFindings = ArchitectureIntelligenceProductBridge.ToFindings([candidate],
                new Dictionary<string, EvidenceValidationResult> { [candidate.FindingId] = priorProof })
        };
        RecordingFindingsRepository findings = new();
        ServiceCollection services = new();
        services.AddSingleton<IFindingsSnapshotRepository>(findings);
        services.AddSingleton(verifier);
        await using ServiceProvider provider = services.BuildServiceProvider();
        var published = await new ArchitectureIntelligenceProductPublishService(provider)
            .PublishAsync(result, tenant, workspace, project, run);

        published.Published.Should().Be(shouldPublish);
        if (shouldPublish)
        {
            Finding saved = findings.Saved.Should().ContainSingle().Which.Findings.Should().ContainSingle().Which;
            saved.Title.Should().Be(ScopedPublicNetworkAccessVerifier.Title(assetId));
            var proof = JsonSerializer.Deserialize<PublicNetworkAccessVerification>(
                saved.Properties[ArchitectureIntelligenceProductPublishService.InventoryVerificationProperty])!;
            proof.Evidence!.VerifierVersion.Should().Be(InventoryPublicNetworkAccessVerifier.VerifierVersion);
            proof.Evidence.ProjectId.Should().Be(scope.ProjectId);
            proof.Evidence.ResourceRowId.Should().Be(rowId);
        }
        else
        {
            findings.Saved.Should().BeEmpty();
        }

        if (revokeShare || cacheHit)
            snapshots.Verify(x => x.TryGetBySnapshotIdAsync(
                It.IsAny<ScopeContext>(), snapshotId, It.IsAny<CancellationToken>()), Times.Once);

        if (stale || foreign)
            snapshots.Verify(x => x.ListResourcesAndPropertiesByCloudResourceIdsAsync(
                It.IsAny<ScopeContext>(), It.IsAny<Guid>(), It.IsAny<IReadOnlyList<Guid>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData("TLS1_2", false, false, false, false, StorageMinimumTlsOutcome.Verified, true)]
    [InlineData("TLS1_1", false, false, false, false, StorageMinimumTlsOutcome.Contradicted, false)]
    [InlineData("TLS1_2", true, false, false, false, StorageMinimumTlsOutcome.Unverified, false)]
    [InlineData("TLS1_2", false, true, false, false, StorageMinimumTlsOutcome.Unverified, false)]
    [InlineData("TLS1_2", false, false, true, false, StorageMinimumTlsOutcome.Verified, false)]
    [InlineData(null, false, false, false, false, StorageMinimumTlsOutcome.Unverified, false)]
    [InlineData("TLS1_2", false, false, false, true, StorageMinimumTlsOutcome.Verified, false)]
    public async Task Scoped_storage_tls_controls_the_gate_and_persisted_finding(
        string? value, bool stale, bool foreign, bool cacheHit, bool revokeShare,
        StorageMinimumTlsOutcome expected, bool shouldPublish)
    {
        ScopeContext scope = new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        Guid architectureId = Guid.NewGuid(), runId = Guid.NewGuid(), snapshotId = Guid.NewGuid();
        Guid assetId = Guid.NewGuid(), rowId = Guid.NewGuid();
        Mock<IScopeContextProvider> scopes = new();
        scopes.Setup(x => x.GetCurrentScope()).Returns(scope);
        Mock<IActorContext> actor = new();
        actor.Setup(x => x.GetActorId()).Returns("reviewer");
        Mock<IRunRepository> runs = new();
        runs.Setup(x => x.GetByIdAsync(It.IsAny<ScopeContext>(), runId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RunRecord { RunId = runId, ArchitectureId = architectureId,
                TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId, ScopeProjectId = scope.ProjectId });
        Mock<IArchitectureShareAccessService> shares = new();
        shares.Setup(x => x.EvaluateAsync(It.IsAny<ScopeContext>(), architectureId, "reviewer",
                true, false, false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ArchitectureShareAccessEvaluation { ArchitectureFound = true, CanRead = true });
        Mock<IArchitectureInventoryBindingService> bindings = new();
        bindings.Setup(x => x.TryGetBindingAsync(It.IsAny<ScopeContext>(), architectureId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ArchitectureInventoryBindingResponse { ArchitectureId = architectureId,
                IsBound = true, SnapshotId = snapshotId });
        Mock<IAzureInventorySnapshotRepository> snapshots = new();
        snapshots.Setup(x => x.TryGetBySnapshotIdAsync(It.IsAny<ScopeContext>(), snapshotId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AzureInventorySnapshotRecord { SnapshotId = snapshotId, TenantId = scope.TenantId,
                WorkspaceId = scope.WorkspaceId, ProjectId = foreign ? Guid.NewGuid() : scope.ProjectId,
                CaptureStatus = AzureInventoryCaptureStatus.Succeeded, CapturedUtc = DateTime.UtcNow.AddHours(stale ? -25 : -1) });
        IReadOnlyList<AzureInventoryResourceRecord> resources =
            [new() { SnapshotId = snapshotId, TenantId = scope.TenantId, ResourceRowId = rowId, CloudResourceId = assetId,
                ResourceType = "Microsoft.Storage/storageAccounts" }];
        IReadOnlyList<AzureInventoryResourcePropertyReadModel> properties =
            [new() { ResourceRowId = rowId, PropertyKey = "properties.minimumTlsVersion", PropertyValue = value }];
        snapshots.Setup(x => x.ListResourcesAndPropertiesByCloudResourceIdsAsync(
                It.IsAny<ScopeContext>(), snapshotId, It.Is<IReadOnlyList<Guid>>(ids => ids.Count == 1 && ids[0] == assetId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((resources, properties));
        var verifier = new ScopedPublicNetworkAccessVerifier(scopes.Object, actor.Object, runs.Object,
            shares.Object, bindings.Object, snapshots.Object);

        string tenant = scope.TenantId.ToString("D"), workspace = scope.WorkspaceId.ToString("D");
        string project = scope.ProjectId.ToString("D"), run = runId.ToString("D");
        var observation = await verifier.VerifyStorageTlsAsync(tenant, workspace, project, run, assetId, default);
        observation.Outcome.Should().Be(expected);

        if (revokeShare)
        {
            shares.Setup(x => x.EvaluateAsync(It.IsAny<ScopeContext>(), architectureId, "reviewer",
                    true, false, false, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ArchitectureShareAccessEvaluation { ArchitectureFound = true, CanRead = false });
        }

        // An authentic excerpt can still lead to the wrong conclusion. Give the
        // semantic reviewer its strongest possible agreement and verify that
        // neither the citation nor that agreement can override scoped inventory.
        const string quote = "Design requirement: the configured minimum TLS version should be 1.2.";
        const string claim = "The storage account is configured with minimum TLS 1.2.";
        var sources = new InMemoryImmutableSourceStore();
        var artifact = sources.Store(new ImmutableSourceArtifact
        {
            ArtifactId = $"{ArchitectureIntelligenceArtifactPrefixes.KnownArtifactIdPrefix}{Guid.NewGuid():N}",
            TenantId = tenant, ContentType = "text/plain", Version = "1",
        }, System.Text.Encoding.UTF8.GetBytes(quote));
        var semanticReviewer = new Mock<IArchitectureIntelligenceLlmGateway>(MockBehavior.Strict);
        semanticReviewer.Setup(x => x.AssessSemanticSupportAsync(claim,
                It.Is<IReadOnlyList<string>>(quotes => quotes.Count == 1 && quotes[0] == quote), It.IsAny<CancellationToken>()))
            .ReturnsAsync((SemanticSupportAssessment?)SemanticSupportAssessment.Supports);
        SpecialistReviewFinding candidate = new()
        {
            FindingId = "asset-claim", Title = claim, EvidenceArtifactIds = [artifact.ArtifactId],
            StorageMinimumTls12ResourceId = assetId, Confidence = 1,
        };
        EvidenceValidationResult validation = await new EvidenceValidationPipeline(semanticReviewer.Object)
            .ValidateAsync(candidate.FindingId, candidate.EvidenceArtifactIds, [quote], sources, claim);
        validation.OverallPassedIntegrity.Should().BeTrue();
        validation.CitationProbe.Should().Be(CitationProbeOutcome.SurvivedWithinCitedSources);
        validation.SemanticMethod.Should().Be(SemanticAssessmentMethod.Model);
        validation.SemanticAssessment.Should().Be(SemanticSupportAssessment.Supports);
        validation.StorageMinimumTls = observation;
        var decision = new TrustPublishGate().Decide([candidate], [], [validation], []);
        decision.PublishableFindings.Should().HaveCount(expected == StorageMinimumTlsOutcome.Verified ? 1 : 0);

        candidate.StorageMinimumTls12ResourceId = null;
        new TrustPublishGate().Decide([candidate], [], [validation], []).PublishableFindings.Should().BeEmpty();
        candidate.StorageMinimumTls12ResourceId = assetId;

        // Exercise publication with a previously prepared product finding, even when the current record contradicts it.
        var priorProof = new EvidenceValidationResult { FindingId = candidate.FindingId,
            StorageMinimumTls = new(assetId, StorageMinimumTlsOutcome.Verified, snapshotId, DateTime.UtcNow, rowId, "1.2") };
        ClosedLoopReasoningResult result = new()
        {
            CacheHit = cacheHit,
            ProductFindings = ArchitectureIntelligenceProductBridge.ToFindings([candidate],
                new Dictionary<string, EvidenceValidationResult> { [candidate.FindingId] = priorProof })
        };
        RecordingFindingsRepository findings = new();
        ServiceCollection services = new();
        services.AddSingleton<IFindingsSnapshotRepository>(findings);
        services.AddSingleton(verifier);
        await using ServiceProvider provider = services.BuildServiceProvider();
        var published = await new ArchitectureIntelligenceProductPublishService(provider)
            .PublishAsync(result, tenant, workspace, project, run);

        published.Published.Should().Be(shouldPublish);
        if (shouldPublish)
        {
            Finding saved = findings.Saved.Should().ContainSingle().Which.Findings.Should().ContainSingle().Which;
            saved.Title.Should().Be(ScopedPublicNetworkAccessVerifier.StorageTlsTitle(assetId));
            var proof = JsonSerializer.Deserialize<StorageMinimumTlsVerification>(
                saved.Properties[ArchitectureIntelligenceProductPublishService.StorageTlsVerificationProperty])!;
            proof.Version.Should().Be(StorageMinimumTlsVerification.VerifierVersion);
            proof.ProjectId.Should().Be(scope.ProjectId);
            proof.ResourceRowId.Should().Be(rowId);
            proof.ObservedVersion.Should().Be("1.2");
        }
        else
        {
            findings.Saved.Should().BeEmpty();
        }

        if (revokeShare || cacheHit)
            snapshots.Verify(x => x.TryGetBySnapshotIdAsync(
                It.IsAny<ScopeContext>(), snapshotId, It.IsAny<CancellationToken>()), Times.Once);

        if (stale || foreign)
            snapshots.Verify(x => x.ListResourcesAndPropertiesByCloudResourceIdsAsync(
                It.IsAny<ScopeContext>(), It.IsAny<Guid>(), It.IsAny<IReadOnlyList<Guid>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData("false", false, false, false, false, StorageSharedKeyVerificationOutcome.Verified, true)]
    [InlineData("true", false, false, false, false, StorageSharedKeyVerificationOutcome.Contradicted, false)]
    [InlineData("false", true, false, false, false, StorageSharedKeyVerificationOutcome.Unverified, false)]
    [InlineData("false", false, true, false, false, StorageSharedKeyVerificationOutcome.Unverified, false)]
    [InlineData("false", false, false, true, false, StorageSharedKeyVerificationOutcome.Verified, false)]
    [InlineData(null, false, false, false, false, StorageSharedKeyVerificationOutcome.Unverified, false)]
    [InlineData("false", false, false, false, true, StorageSharedKeyVerificationOutcome.Verified, false)]
    public async Task Scoped_storage_shared_key_controls_the_gate_and_persisted_finding(
        string? value, bool stale, bool foreign, bool cacheHit, bool revokeShare,
        StorageSharedKeyVerificationOutcome expected, bool shouldPublish)
    {
        ScopeContext scope = new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        Guid architectureId = Guid.NewGuid(), runId = Guid.NewGuid(), snapshotId = Guid.NewGuid();
        Guid assetId = Guid.NewGuid(), rowId = Guid.NewGuid();
        Mock<IScopeContextProvider> scopes = new();
        scopes.Setup(x => x.GetCurrentScope()).Returns(scope);
        Mock<IActorContext> actor = new();
        actor.Setup(x => x.GetActorId()).Returns("reviewer");
        Mock<IRunRepository> runs = new();
        runs.Setup(x => x.GetByIdAsync(It.IsAny<ScopeContext>(), runId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RunRecord { RunId = runId, ArchitectureId = architectureId,
                TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId, ScopeProjectId = scope.ProjectId });
        Mock<IArchitectureShareAccessService> shares = new();
        shares.Setup(x => x.EvaluateAsync(It.IsAny<ScopeContext>(), architectureId, "reviewer",
                true, false, false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ArchitectureShareAccessEvaluation { ArchitectureFound = true, CanRead = true });
        Mock<IArchitectureInventoryBindingService> bindings = new();
        bindings.Setup(x => x.TryGetBindingAsync(It.IsAny<ScopeContext>(), architectureId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ArchitectureInventoryBindingResponse { ArchitectureId = architectureId,
                IsBound = true, SnapshotId = snapshotId });
        Mock<IAzureInventorySnapshotRepository> snapshots = new();
        snapshots.Setup(x => x.TryGetBySnapshotIdAsync(It.IsAny<ScopeContext>(), snapshotId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AzureInventorySnapshotRecord { SnapshotId = snapshotId, TenantId = scope.TenantId,
                WorkspaceId = scope.WorkspaceId, ProjectId = foreign ? Guid.NewGuid() : scope.ProjectId,
                CaptureStatus = AzureInventoryCaptureStatus.Succeeded, CapturedUtc = DateTime.UtcNow.AddHours(stale ? -25 : -1) });
        IReadOnlyList<AzureInventoryResourceRecord> resources =
            [new() { SnapshotId = snapshotId, TenantId = scope.TenantId, ResourceRowId = rowId, CloudResourceId = assetId,
                ResourceType = "Microsoft.Storage/storageAccounts" }];
        IReadOnlyList<AzureInventoryResourcePropertyReadModel> properties =
            [new() { ResourceRowId = rowId, PropertyKey = "properties.allowSharedKeyAccess", PropertyValue = value }];
        snapshots.Setup(x => x.ListResourcesAndPropertiesByCloudResourceIdsAsync(
                It.IsAny<ScopeContext>(), snapshotId, It.Is<IReadOnlyList<Guid>>(ids => ids.Count == 1 && ids[0] == assetId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((resources, properties));
        var verifier = new ScopedPublicNetworkAccessVerifier(scopes.Object, actor.Object, runs.Object,
            shares.Object, bindings.Object, snapshots.Object);

        string tenant = scope.TenantId.ToString("D"), workspace = scope.WorkspaceId.ToString("D");
        string project = scope.ProjectId.ToString("D"), run = runId.ToString("D");
        var observation = await verifier.VerifyStorageSharedKeyAsync(tenant, workspace, project, run, assetId, default);
        observation.Outcome.Should().Be(expected);

        if (revokeShare)
        {
            shares.Setup(x => x.EvaluateAsync(It.IsAny<ScopeContext>(), architectureId, "reviewer",
                    true, false, false, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ArchitectureShareAccessEvaluation { ArchitectureFound = true, CanRead = false });
        }

        SpecialistReviewFinding candidate = new()
        {
            FindingId = "asset-claim", Title = "The data plane never accepts Shared Key access.",
            StorageSharedKeyAccessDisabledResourceId = assetId, Confidence = 1,
        };
        EvidenceValidationResult validation = new()
        {
            FindingId = candidate.FindingId, OverallPassedIntegrity = true,
            SemanticAssessment = SemanticSupportAssessment.Supports, StorageSharedKeyAccess = observation,
        };
        var decision = new TrustPublishGate().Decide([candidate], [], [validation], []);
        new TrustPublishGate().Decide([candidate], [], [new EvidenceValidationResult
        {
            FindingId = candidate.FindingId, OverallPassedIntegrity = true,
            SemanticAssessment = SemanticSupportAssessment.Supports,
        }], []).PublishableFindings.Should().BeEmpty();
        decision.PublishableFindings.Should().HaveCount(expected == StorageSharedKeyVerificationOutcome.Verified ? 1 : 0);

        candidate.StorageSharedKeyAccessDisabledResourceId = null;
        new TrustPublishGate().Decide([candidate], [], [validation], []).PublishableFindings.Should().BeEmpty();
        candidate.StorageSharedKeyAccessDisabledResourceId = assetId;

        // Exercise publication with a previously prepared product finding, even when the current record contradicts it.
        var priorProof = new EvidenceValidationResult { FindingId = candidate.FindingId,
            StorageSharedKeyAccess = new(assetId, StorageSharedKeyVerificationOutcome.Verified, snapshotId, DateTime.UtcNow, rowId)
        {
            TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId, ProjectId = scope.ProjectId, ObservedEnabled = false,
        } };
        ClosedLoopReasoningResult result = new()
        {
            CacheHit = cacheHit,
            ProductFindings = ArchitectureIntelligenceProductBridge.ToFindings([candidate],
                new Dictionary<string, EvidenceValidationResult> { [candidate.FindingId] = priorProof })
        };
        RecordingFindingsRepository findings = new();
        ServiceCollection services = new();
        services.AddSingleton<IFindingsSnapshotRepository>(findings);
        services.AddSingleton(verifier);
        await using ServiceProvider provider = services.BuildServiceProvider();
        var published = await new ArchitectureIntelligenceProductPublishService(provider)
            .PublishAsync(result, tenant, workspace, project, run);

        published.Published.Should().Be(shouldPublish);
        if (shouldPublish)
        {
            Finding saved = findings.Saved.Should().ContainSingle().Which.Findings.Should().ContainSingle().Which;
            saved.Title.Should().Be(ScopedPublicNetworkAccessVerifier.StorageSharedKeyTitle(assetId));
            var proof = JsonSerializer.Deserialize<StorageSharedKeyVerification>(
                saved.Properties[ArchitectureIntelligenceProductPublishService.StorageSharedKeyVerificationProperty])!;
            proof.VerifierVersion.Should().Be(StorageSharedKeyVerification.CurrentVerifierVersion);
            proof.ProjectId.Should().Be(scope.ProjectId);
            proof.ResourceRowId.Should().Be(rowId);
            proof.ObservedEnabled.Should().BeFalse();
            proof.SnapshotId.Should().Be(snapshotId);
            proof.TenantId.Should().Be(scope.TenantId);
        }
        else
        {
            findings.Saved.Should().BeEmpty();
        }

        if (revokeShare || cacheHit)
            snapshots.Verify(x => x.TryGetBySnapshotIdAsync(
                It.IsAny<ScopeContext>(), snapshotId, It.IsAny<CancellationToken>()), Times.Once);

        if (stale || foreign)
            snapshots.Verify(x => x.ListResourcesAndPropertiesByCloudResourceIdsAsync(
                It.IsAny<ScopeContext>(), It.IsAny<Guid>(), It.IsAny<IReadOnlyList<Guid>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public void Unlinked_authority_drops_both_typed_and_text_only_shared_key_claims()
    {
        var typed = new Finding { Title = "Azure Storage configuration" };
        typed.Properties[ScopedPublicNetworkAccessVerifier.StorageSharedKeyResourceProperty] = Guid.NewGuid().ToString("D");
        typed.Properties[ArchitectureIntelligenceProductPublishService.StorageSharedKeyVerificationProperty] = "stale proof";
        var text = new Finding { Title = "Shared Key access is disabled" };
        var ordinary = new Finding { Title = "A differently scoped queue was observed" };

        ArchitectureIntelligenceProductPublishService.FilterForUnlinkedAuthorityRun([typed, text, ordinary])
            .Should().ContainSingle().Which.Should().BeSameAs(ordinary);
        typed.Properties.Should().NotContainKey(ArchitectureIntelligenceProductPublishService.StorageSharedKeyVerificationProperty);
    }

    private sealed class RecordingFindingsRepository : IFindingsSnapshotRepository
    {
        public List<FindingsSnapshot> Saved { get; } = [];

        public Task SaveAsync(
            FindingsSnapshot snapshot,
            CancellationToken ct,
            IDbConnection? connection = null,
            IDbTransaction? transaction = null)
        {
            Saved.Add(snapshot);
            return Task.CompletedTask;
        }

        public Task<FindingsSnapshot?> GetByIdAsync(ScopeContext scope, Guid findingsSnapshotId, CancellationToken ct) =>
            Task.FromResult<FindingsSnapshot?>(null);

        public Task<FindingsSnapshot?> GetCoverageProjectionByIdAsync(
            ScopeContext scope,
            Guid findingsSnapshotId,
            CancellationToken ct) =>
            Task.FromResult<FindingsSnapshot?>(null);

        public Task<FindingRecordMetadataPage> ListFindingRecordsKeysetAsync(
            ScopeContext scope,
            Guid findingsSnapshotId,
            int? cursorSortOrder,
            Guid? cursorFindingRecordId,
            int? cursorPriorityRank,
            string? severity,
            string? category,
            string? findingType,
            int take,
            bool orderByPriority,
            CancellationToken ct) =>
            Task.FromResult(new FindingRecordMetadataPage([], HasMore: false));

        public Task UpdatePriorityRanksAsync(
            ScopeContext scope,
            Guid findingsSnapshotId,
            IReadOnlyList<(string FindingId, int PriorityRank)> ranks,
            CancellationToken ct) =>
            Task.CompletedTask;
    }

    private sealed class RecordingRecommendationRepository : IRecommendationRepository
    {
        public List<RecommendationRecord> Upserted { get; } = [];

        public Task UpsertAsync(RecommendationRecord recommendation, CancellationToken ct)
        {
            Upserted.Add(recommendation);
            return Task.CompletedTask;
        }

        public Task<RecommendationRecord?> GetByIdAsync(ScopeContext scope, Guid recommendationId, CancellationToken ct)
        {
            _ = scope;
            _ = recommendationId;
            _ = ct;
            return Task.FromResult<RecommendationRecord?>(null);
        }

        public Task<IReadOnlyList<RecommendationRecord>> ListByRunAsync(
            Guid tenantId,
            Guid workspaceId,
            Guid projectId,
            Guid runId,
            CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<RecommendationRecord>>([]);

        public Task<IReadOnlyList<RecommendationRecord>> ListByScopeAsync(
            Guid tenantId,
            Guid workspaceId,
            Guid projectId,
            string? status,
            int take,
            CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<RecommendationRecord>>([]);
    }
}
