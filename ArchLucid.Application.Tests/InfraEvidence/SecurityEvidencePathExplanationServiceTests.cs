using System.Text.Json;

using ArchLucid.Application.ArchitectureIntelligence;
using ArchLucid.Application.InfraEvidence;
using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Contracts.ArchitectureIntelligence;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Llm;
using ArchLucid.Core.Llm.Redaction;
using ArchLucid.Core.Scoping;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

using Moq;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class SecurityEvidencePathExplanationServiceTests
{
    private static readonly Guid TenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid WorkspaceId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid ProjectId = Guid.Parse("33333333-3333-3333-3333-333333333333");

    [Fact]
    public async Task Synthetic_recovery_response_is_not_used_as_customer_explanation()
    {
        Guid pathId = Guid.NewGuid();
        ScopeContext scope = CreateScope();
        InMemoryPathRepository paths = new();
        paths.StoredPaths.Add(CreatePath(pathId, PathConfidenceBand.Probable));
        paths.StoredHops.Add(CreateHop(pathId, 1, "evidence-1"));
        CapturingExplanationRepository persisted = new();
        Mock<IIndependentProviderQualityObserver> observer = new(MockBehavior.Strict);
        Mock<IIndependentProviderQualitySample> sample = new(MockBehavior.Strict);
        const string modelText = "Synthetic output must never enter the explanation.";
        sample.SetupGet(x => x.IsSyntheticRecovery).Returns(true);
        sample.Setup(x => x.RecordAsync(scope, It.IsAny<Guid>(), IndependentProviderClaimOutcome.Unknown, false,
                null, It.IsAny<CancellationToken>()))
            .Callback(() => persisted.LastInserted.Should().NotBeNull())
            .Returns(Task.CompletedTask);
        observer.Setup(x => x.ObserveAsync(It.IsAny<Func<CancellationToken, Task<string>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((BuildPathExplanationLlmJson(pathId, ["evidence-1"], modelText),
                (IIndependentProviderQualitySample?)sample.Object));

        var sut = CreateSut(paths, persisted, Mock.Of<IAgentCompletionClient>(), CreatePassthroughRedactor(),
            qualityObserver: observer.Object);
        var response = await sut.TryBuildExplanationAsync(scope, pathId, useSimulator: false, allowInsufficientEvidence: false);

        response.Succeeded.Should().BeTrue();
        persisted.LastInserted!.ExecutiveSummary.Should().NotContain(modelText);
        persisted.LastInserted.ProvenanceKind.Should().Be(ProvenanceKind.DeterministicInference);
        persisted.LastInserted.ModelOutputRejection.Should().Contain("synthetic provider recovery");
        sample.Verify(x => x.RecordAsync(scope, persisted.LastInserted.ExplanationId, IndependentProviderClaimOutcome.Unknown,
            false, null, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task TryBuildExplanationAsync_insufficient_evidence_skips_by_default()
    {
        Guid pathId = Guid.NewGuid();
        ScopeContext scope = CreateScope();

        InMemoryPathRepository pathRepository = new();
        pathRepository.StoredPaths.Add(CreatePath(pathId, PathConfidenceBand.InsufficientEvidence));
        pathRepository.StoredHops.Add(CreateHop(pathId, 1, "evidence-1"));

        SecurityEvidencePathExplanationService sut = CreateSut(
            pathRepository,
            new CapturingExplanationRepository(),
            Mock.Of<IAgentCompletionClient>(),
            Mock.Of<IPromptRedactor>());

        SecurityEvidencePathExplanationResult result = await sut.TryBuildExplanationAsync(
            scope,
            pathId,
            useSimulator: true,
            allowInsufficientEvidence: false);

        result.Succeeded.Should().BeFalse();
        result.ErrorMessage.Should().Contain("InsufficientEvidence");
    }

    [Fact]
    public async Task TryBuildExplanationAsync_simulator_citations_are_subset_of_hop_evidence_refs()
    {
        Guid pathId = Guid.NewGuid();
        ScopeContext scope = CreateScope();

        InMemoryPathRepository pathRepository = new();
        pathRepository.StoredPaths.Add(CreatePath(pathId, PathConfidenceBand.Possible));
        pathRepository.StoredHops.Add(CreateHop(pathId, 1, "evidence-allowed"));
        pathRepository.StoredHops.Add(CreateHop(pathId, 2, "evidence-allowed-2"));

        CapturingExplanationRepository explanationRepository = new();

        SecurityEvidencePathExplanationService sut = CreateSut(
            pathRepository,
            explanationRepository,
            Mock.Of<IAgentCompletionClient>(),
            Mock.Of<IPromptRedactor>());

        SecurityEvidencePathExplanationResult result = await sut.TryBuildExplanationAsync(
            scope,
            pathId,
            useSimulator: true,
            allowInsufficientEvidence: false);

        result.Succeeded.Should().BeTrue();
        result.Explanation.Should().NotBeNull();
        result.Explanation!.CitedEvidenceRefs.Should().Contain($"path:{pathId:D}");
        result.Explanation.CitedEvidenceRefs.Should().OnlyContain(
            reference => reference == $"path:{pathId:D}"
                || reference == "evidence-allowed"
                || reference == "evidence-allowed-2");
        result.Explanation.SimulatorLabel.Should().Be(SecurityEvidencePathExplanationBuilder.SimulatorLabel);
    }

    [Fact]
    public async Task TryBuildExplanationAsync_llm_path_invokes_redactor()
    {
        Guid pathId = Guid.NewGuid();
        ScopeContext scope = CreateScope();

        InMemoryPathRepository pathRepository = new();
        pathRepository.StoredPaths.Add(CreatePath(pathId, PathConfidenceBand.Probable));
        pathRepository.StoredHops.Add(CreateHop(pathId, 1, "evidence-1"));

        Mock<IAgentCompletionClient> llm = new();
        llm
            .Setup(client => client.CompleteJsonAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<int?>(),
                It.IsAny<float?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(ReadFixture("path-explanation-cited.json", pathId));

        Mock<IPromptRedactor> redactor = new();
        redactor
            .Setup(item => item.Redact(It.IsAny<string?>()))
            .Returns((string? input) => new PromptRedactionOutcome(input ?? string.Empty, new Dictionary<string, int>()));

        SecurityEvidencePathExplanationService sut = CreateSut(
            pathRepository,
            new CapturingExplanationRepository(),
            llm.Object,
            redactor.Object);

        SecurityEvidencePathExplanationResult result = await sut.TryBuildExplanationAsync(
            scope,
            pathId,
            useSimulator: false,
            allowInsufficientEvidence: false);

        result.Succeeded.Should().BeTrue();
        redactor.Verify(item => item.Redact(It.IsAny<string?>()), Times.Once);
        result.Explanation!.ProvenanceKind.Should().Be(ProvenanceKind.AiInference);
        result.Explanation.ModelOutputRejection.Should().BeNull();
        result.Explanation.ExecutiveSummary.Should().StartWith("Model commentary (not independently verified):");
        llm.Verify(
            client => client.CompleteJsonAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                SecurityEvidencePathExplanationService.PathExplanationMaxOutputTokens,
                It.IsAny<float?>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Theory]
    [InlineData("tokens", "token budget")]
    [InlineData("cost", "cost budget")]
    [InlineData("tenant", "tenant AI")]
    [InlineData("deadline", "deadline elapsed")]
    public async Task Verification_budget_falls_back_to_stored_evidence_and_leaves_claim_unverified(
        string limit, string expectedReason)
    {
        Guid pathId = Guid.NewGuid();
        InMemoryPathRepository paths = new();
        paths.StoredPaths.Add(CreatePath(pathId, PathConfidenceBand.Probable));
        paths.StoredHops.Add(CreateHop(pathId, 1, "evidence-1"));

        Mock<IAgentCompletionClient> llm = new(MockBehavior.Strict);
        ArchitectureIntelligencePipelineOptions options = new()
        {
            SemanticVerificationTokenAllowance = limit == "tokens" ? 0 : 16_384,
            SemanticVerificationEstimatedUsdAllowance = limit == "cost" ? 0m : 0.25m,
        };
        FakeTimeProvider clock = new();
        TaskCompletionSource<string> lateReply = new(TaskCreationOptions.RunContinuationsAsynchronously);
        if (limit == "deadline")
        {
            llm.Setup(client => client.CompleteJsonAsync(It.IsAny<string>(), It.IsAny<string>(),
                    SecurityEvidencePathExplanationService.PathExplanationMaxOutputTokens, null, It.IsAny<CancellationToken>()))
                .Returns(lateReply.Task);
        }
        else if (limit == "tenant")
        {
            llm.Setup(client => client.CompleteJsonAsync(It.IsAny<string>(), It.IsAny<string>(),
                    SecurityEvidencePathExplanationService.PathExplanationMaxOutputTokens, null, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new LlmTokenQuotaExceededException("Budget exhausted."));
        }

        CapturingExplanationRepository persisted = new();
        var service = CreateSut(paths, persisted, llm.Object, CreatePassthroughRedactor(),
            verificationOptions: options, timeProvider: clock);
        var pending = service.TryBuildExplanationAsync(CreateScope(), pathId, useSimulator: false, allowInsufficientEvidence: false);
        if (limit == "deadline")
            clock.Advance(TimeSpan.FromSeconds(11));

        var result = await pending.WaitAsync(TimeSpan.FromSeconds(2));
        if (limit == "deadline")
            lateReply.SetResult(ReadFixture("path-explanation-cited.json", pathId));

        result.Succeeded.Should().BeTrue();
        var explanation = persisted.LastInserted!;
        explanation.ProvenanceKind.Should().Be(ProvenanceKind.DeterministicInference);
        explanation.CitedEvidenceRefs.Should().Contain("evidence-1");
        explanation.ModelOutputRejection.Should().Contain(expectedReason).And.Contain("remains unverified");
        if (limit is "tokens" or "cost")
            llm.VerifyNoOtherCalls();
        else
            llm.Verify(client => client.CompleteJsonAsync(It.IsAny<string>(), It.IsAny<string>(),
                SecurityEvidencePathExplanationService.PathExplanationMaxOutputTokens, null, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Material_path_uses_reserved_capacity_and_persists_a_review_handoff_on_timeout()
    {
        Guid ordinaryId = Guid.NewGuid(), deniedId = Guid.NewGuid(), materialId = Guid.NewGuid();
        InMemoryPathRepository paths = new();
        paths.StoredPaths.Add(CreatePath(ordinaryId, PathConfidenceBand.Probable));
        paths.StoredPaths.Add(CreatePath(deniedId, PathConfidenceBand.Probable));
        paths.StoredPaths.Add(CreatePath(materialId, PathConfidenceBand.Probable, crownJewelAssertionId: Guid.NewGuid()));
        paths.StoredHops.Add(CreateHop(ordinaryId, 1, "evidence-1"));
        paths.StoredHops.Add(CreateHop(deniedId, 1, "evidence-1"));
        paths.StoredHops.Add(CreateHop(materialId, 1, "evidence-1"));

        FakeTimeProvider clock = new();
        var lateReply = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        Mock<IAgentCompletionClient> provider = new(MockBehavior.Strict);
        provider.SetupSequence(client => client.CompleteJsonAsync(It.IsAny<string>(), It.IsAny<string>(),
                SecurityEvidencePathExplanationService.PathExplanationMaxOutputTokens, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ReadFixture("path-explanation-cited.json", ordinaryId))
            .Returns(lateReply.Task);
        CapturingExplanationRepository persisted = new();
        var service = CreateSut(paths, persisted, provider.Object, CreatePassthroughRedactor(),
            verificationOptions: new()
            {
                SemanticVerificationTokenAllowance = 32_768,
                SemanticVerificationEstimatedUsdAllowance = 0.02m,
            }, timeProvider: clock);
        var scope = CreateScope();

        var ordinary = await service.TryBuildExplanationAsync(scope, ordinaryId, false, false);
        ordinary.Explanation!.ProvenanceKind.Should().Be(ProvenanceKind.AiInference);
        var denied = await service.TryBuildExplanationAsync(scope, deniedId, false, false);
        denied.Explanation!.ModelOutputRejection.Should().Contain("cost budget").And.NotContain("Human review required");
        provider.Verify(client => client.CompleteJsonAsync(It.IsAny<string>(), It.IsAny<string>(),
            SecurityEvidencePathExplanationService.PathExplanationMaxOutputTokens, null, It.IsAny<CancellationToken>()), Times.Once);

        var pending = service.TryBuildExplanationAsync(scope, materialId, false, false);
        provider.Verify(client => client.CompleteJsonAsync(It.IsAny<string>(), It.IsAny<string>(),
            SecurityEvidencePathExplanationService.PathExplanationMaxOutputTokens, null, It.IsAny<CancellationToken>()), Times.Exactly(2));
        clock.Advance(TimeSpan.FromSeconds(11));
        var result = await pending.WaitAsync(TimeSpan.FromSeconds(2));
        lateReply.SetResult(ReadFixture("path-explanation-cited.json", materialId));

        result.Succeeded.Should().BeTrue();
        var explanation = persisted.LastInserted!;
        result.Explanation.Should().BeSameAs(explanation);
        explanation.PathId.Should().Be(materialId);
        explanation.TenantId.Should().Be(scope.TenantId);
        explanation.CitedEvidenceRefs.Should().Contain("evidence-1");
        explanation.ProvenanceKind.Should().Be(ProvenanceKind.DeterministicInference);
        explanation.InventoryFalsification.Should().BeNull();
        explanation.ModelOutputRejection.Should().Contain("deadline elapsed").And.Contain("remains unverified")
            .And.Contain("Human review required").And.Contain("cited, scoped evidence");
        explanation.ModelOutputRejection!.Length.Should().BeLessThanOrEqualTo(512);
        provider.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(true, false, false)]
    [InlineData(true, true, false)]
    [InlineData(false, false, false)]
    [InlineData(true, false, true)]
    public async Task Intended_reachability_summary_cannot_turn_valid_inventory_citations_into_live_proof(
        bool startsAtPublicIp, bool wrongSnapshot, bool useSimulator)
    {
        const string publicIp = "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/publicIPAddresses/pip1";
        const string otherSource = "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/networkInterfaces/nic1";
        const string target = "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Compute/virtualMachines/vm1";
        const string overclaim = "This resource is reachable from the internet.";
        Guid pathId = Guid.NewGuid();
        SecurityEvidencePathRecord path = CreatePath(pathId, PathConfidenceBand.Confirmed, pathKind: PathKind.IntendedReachability);
        string source = startsAtPublicIp ? publicIp : otherSource;
        string reference = ReachabilityPathMaterializer.EvidenceReference(
            wrongSnapshot ? Guid.NewGuid() : path.SnapshotId, GraphEdgeTypes.Exposes, source, target);
        InMemoryPathRepository paths = new();
        paths.StoredPaths.Add(path);
        paths.StoredHops.Add(new SecurityEvidencePathHopRecord
        {
            HopRowId = Guid.NewGuid(),
            PathId = pathId,
            TenantId = path.TenantId,
            HopOrdinal = 1,
            FromNodeId = source,
            ToNodeId = target,
            EdgeType = GraphEdgeTypes.Exposes,
            EvidenceReference = reference,
            ProvenanceKind = ProvenanceKind.ObservedFact,
            HopConfidenceBand = PathConfidenceBand.Confirmed,
        });

        string response = JsonSerializer.Serialize(new
        {
            executiveSummary = overclaim,
            businessImpactHypotheses = new[] { overclaim },
            proposedRemediation = new { recommendedChange = overclaim },
            citedEvidenceRefs = new[] { reference },
        });
        Mock<IAgentCompletionClient> completion = new(MockBehavior.Strict);
        completion.Setup(client => client.CompleteJsonAsync(It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<int?>(), It.IsAny<float?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);
        CapturingExplanationRepository persisted = new();
        var sut = CreateSut(paths, persisted, completion.Object, CreatePassthroughRedactor());

        var result = await sut.TryBuildExplanationAsync(CreateScope(), pathId, useSimulator, allowInsufficientEvidence: false);

        result.Succeeded.Should().BeTrue();
        var record = Assert.IsType<SecurityEvidencePathExplanationRecord>(result.Explanation);
        record.Should().BeSameAs(persisted.LastInserted);
        string expected = (startsAtPublicIp && !wrongSnapshot ? "Public IP recorded. " : string.Empty)
            + "Live reachability was not tested. "
            + (wrongSnapshot ? "Stored configuration is incomplete for this intended path."
                : "This path is inferred from stored configuration.");
        record.ExecutiveSummary.Should().Be(expected);
        record.CitedEvidenceRefs.Should().Contain($"path:{pathId:D}");
        if (wrongSnapshot)
            record.CitedEvidenceRefs.Should().NotContain(reference);
        else
            record.CitedEvidenceRefs.Should().Contain(reference);
        record.ProvenanceKind.Should().Be(ProvenanceKind.DeterministicInference);
        record.ModelOutputRejection.Should().BeNull("the citation is allowed and the claim is excluded by construction");
        var customerResponse = SecurityEvidencePathExplanationBuilder.MapResponse(record);
        customerResponse.ExecutiveSummary.Should().Be(expected);
        JsonSerializer.Serialize(customerResponse).Should().NotContain(overclaim);
        completion.Verify(client => client.CompleteJsonAsync(It.IsAny<string>(), It.IsAny<string>(),
            It.IsAny<int?>(), It.IsAny<float?>(), It.IsAny<CancellationToken>()),
            useSimulator ? Times.Never() : Times.Once());
    }

    [Theory]
    [InlineData("Disabled", false, false, true, true, null, PathKind.Privilege)]
    [InlineData("Enabled", false, false, true, true, "Refuted", PathKind.Privilege)]
    [InlineData(null, false, false, true, true, "Untestable", PathKind.Privilege)]
    [InlineData("Disabled", true, false, true, true, "Untestable", PathKind.Privilege)]
    [InlineData("Disabled", false, true, true, true, "Untestable", PathKind.Privilege)]
    [InlineData("Disabled", false, false, false, true, "Human review required", PathKind.Privilege)]
    [InlineData("Disabled", false, false, true, false, "Human review required", PathKind.Privilege)]
    [InlineData("Disabled", false, false, true, true, null, PathKind.IntendedReachability)]
    public async Task Public_network_setting_is_rendered_only_from_the_scoped_path_snapshot(
        string? value, bool stale, bool wrongProject, bool typedClaim, bool citesHop, string? rejection, PathKind pathKind)
    {
        ScopeContext scope = CreateScope();
        Guid pathId = Guid.NewGuid(), resourceId = Guid.NewGuid(), rowId = Guid.NewGuid();
        SecurityEvidencePathRecord path = CreatePath(pathId, PathConfidenceBand.Probable, pathKind: pathKind);
        InMemoryPathRepository paths = new();
        paths.StoredPaths.Add(path);
        paths.StoredHops.Add(CreateHop(pathId, 1, "evidence-1", resourceId));

        string modelJson = BuildPathExplanationLlmJson(
            pathId, citesHop ? ["evidence-1"] : [$"path:{pathId:D}"],
            "Public network access is disabled and the asset is unreachable.");
        if (typedClaim)
            modelJson = modelJson.Insert(modelJson.IndexOf('{') + 1, "\"publicNetworkAccessDisabledHopOrdinal\":1,");
        Mock<IAgentCompletionClient> llm = new();
        llm.Setup(client => client.CompleteJsonAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int?>(),
                It.IsAny<float?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(modelJson);

        DateTime captured = DateTime.UtcNow.AddHours(stale ? -25 : -1);
        Mock<IAzureInventorySnapshotRepository> snapshots = new();
        snapshots.Setup(repo => repo.TryGetBySnapshotIdAsync(scope, path.SnapshotId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AzureInventorySnapshotRecord
            {
                SnapshotId = path.SnapshotId, TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId,
                ProjectId = wrongProject ? Guid.NewGuid() : scope.ProjectId,
                CaptureStatus = AzureInventoryCaptureStatus.Succeeded, CapturedUtc = captured,
            });
        IReadOnlyList<AzureInventoryResourceRecord> resources = [new()
        {
            SnapshotId = path.SnapshotId, TenantId = scope.TenantId, CloudResourceId = resourceId, ResourceRowId = rowId,
        }];
        IReadOnlyList<AzureInventoryResourcePropertyReadModel> properties = [new()
        {
            ResourceRowId = rowId, PropertyKey = "properties.publicNetworkAccess", PropertyValue = value,
        }];
        snapshots.Setup(repo => repo.ListResourcesAndPropertiesByCloudResourceIdsAsync(
                scope, path.SnapshotId, It.Is<IReadOnlyList<Guid>>(ids => ids.Count == 1 && ids[0] == resourceId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((resources, properties));

        CapturingExplanationRepository persisted = new();
        Mock<IIndependentProviderQualitySample> sample = new(MockBehavior.Strict);
        sample.SetupGet(x => x.IsSyntheticRecovery).Returns(false);
        IndependentProviderClaimOutcome expected = rejection switch
        {
            null => IndependentProviderClaimOutcome.Supported,
            "Refuted" => IndependentProviderClaimOutcome.Contradicted,
            _ => IndependentProviderClaimOutcome.Unknown,
        };
        sample.Setup(x => x.RecordAsync(scope, It.IsAny<Guid>(), expected, false,
                It.IsAny<InventoryFalsificationProbe?>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        Mock<IIndependentProviderQualityObserver> observer = new(MockBehavior.Strict);
        observer.Setup(x => x.ObserveAsync(
                It.IsAny<Func<CancellationToken, Task<string>>>(), It.IsAny<CancellationToken>()))
            .Returns(async (Func<CancellationToken, Task<string>> complete, CancellationToken token) =>
                (await complete(token), (IIndependentProviderQualitySample?)sample.Object));
        Mock<IAuditService> audit = new(MockBehavior.Strict);
        AuditEvent? recordedAudit = null;
        audit.Setup(x => x.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()))
            .Callback<AuditEvent, CancellationToken>((entry, _) =>
            {
                persisted.LastInserted.Should().NotBeNull();
                recordedAudit = entry;
            })
            .Returns(Task.CompletedTask);
        var sut = CreateSut(paths, persisted, llm.Object, CreatePassthroughRedactor(),
            snapshots: snapshots.Object, qualityObserver: observer.Object, verificationAudit: audit.Object);
        var result = await sut.TryBuildExplanationAsync(scope, pathId, useSimulator: false, allowInsufficientEvidence: false);

        result.Succeeded.Should().BeTrue();
        var explanation = persisted.LastInserted!;
        explanation.ProvenanceKind.Should().Be(ProvenanceKind.DeterministicInference);
        explanation.ExecutiveSummary.Should().NotContain("the asset is unreachable");
        if (pathKind == PathKind.IntendedReachability)
            explanation.ExecutiveSummary.Should().StartWith("Live reachability was not tested.");
        explanation.InventoryFalsification.Should().NotBeNull();
        var probe = explanation.InventoryFalsification!;
        probe.Coverage.Should().Contain("explicit Azure property only");
        probe.Outcome.Should().Be(rejection switch
        {
            null => InventoryFalsificationOutcome.SurvivedWithinTestedScope,
            "Refuted" => InventoryFalsificationOutcome.Refuted,
            "Untestable" => InventoryFalsificationOutcome.Untestable,
            _ => InventoryFalsificationOutcome.HumanReviewRequired,
        });
        if (!stale && !wrongProject && typedClaim && citesHop)
        {
            probe.Verification.Should().NotBeNull();
            var observation = probe.Verification!;
            observation.CloudResourceId.Should().Be(resourceId);
            observation.SnapshotId.Should().Be(path.SnapshotId);
            observation.CapturedUtc.Should().Be(captured);
            observation.Evidence.Should().Be(new PublicNetworkAccessVerificationEvidence(
                InventoryPublicNetworkAccessVerifier.VerifierVersion, scope.TenantId, scope.WorkspaceId,
                scope.ProjectId, rowId, "properties.publicNetworkAccess", 24));
        }
        else
        {
            probe.Verification.Should().BeNull();
        }

        if (rejection is null)
        {
            explanation.ModelOutputRejection.Should().BeNull();
            explanation.ExecutiveSummary.Should().Contain("publicNetworkAccess=Disabled")
                .And.Contain(InventoryPublicNetworkAccessVerifier.VerifierVersion)
                .And.Contain("does not establish network reachability or live state")
                .And.Contain("survived within the tested scope");
        }
        else
        {
            explanation.ModelOutputRejection.Should().Contain(rejection);
            explanation.ModelOutputRejection!.Length.Should().BeLessThanOrEqualTo(512);
            explanation.ExecutiveSummary.Should().NotContain("publicNetworkAccess=Disabled");
        }

        sample.Verify(x => x.RecordAsync(scope, explanation.ExplanationId, expected, false,
            It.Is<InventoryFalsificationProbe?>(record => ReferenceEquals(record, explanation.InventoryFalsification)),
            It.IsAny<CancellationToken>()), Times.Once);
        sample.VerifyGet(x => x.IsSyntheticRecovery, Times.Once);
        sample.VerifyNoOtherCalls();
        audit.Verify(x => x.LogAsync(It.IsAny<AuditEvent>(), It.IsAny<CancellationToken>()), Times.Once);
        var entry = Assert.IsType<AuditEvent>(recordedAudit);
        entry.EventType.Should().Be(AuditEventTypes.SecurityEvidencePathVerificationRecorded);
        entry.ArtifactId.Should().Be(explanation.ExplanationId);
        entry.ProjectId.Should().Be(scope.ProjectId);
        using var auditJson = System.Text.Json.JsonDocument.Parse(entry.DataJson);
        auditJson.RootElement.GetProperty("explanationId").GetGuid().Should().Be(explanation.ExplanationId);
        var auditableProof = auditJson.RootElement.GetProperty("verificationProvenance")
            .Deserialize<FindingVerificationProvenance>(InventoryVerificationProvenanceProjection.JsonOptions);
        auditableProof.Should().Be(InventoryVerificationProvenanceProjection.FromProbe(scope,
            VerificationSubjectKind.SecurityEvidencePath, pathId.ToString("D"), path.SnapshotId, path.SnapshotId,
            probe, explanation.CreatedUtc));
        entry.DataJson.Should().NotContain("the asset is unreachable");

        if (stale || wrongProject || !typedClaim || !citesHop)
            snapshots.Verify(repo => repo.ListResourcesAndPropertiesByCloudResourceIdsAsync(
                It.IsAny<ScopeContext>(), It.IsAny<Guid>(), It.IsAny<IReadOnlyList<Guid>>(), It.IsAny<CancellationToken>()),
                Times.Never);
    }

    [Theory]
    [InlineData("TLS1_2", false, false, true, true, null)]
    [InlineData("TLS1_1", false, false, true, true, "contradicts")]
    [InlineData(null, false, false, true, true, "remains unverified")]
    [InlineData("TLS1_2", true, false, true, true, "remains unverified")]
    [InlineData("TLS1_2", false, true, true, true, "remains unverified")]
    [InlineData("TLS1_2", false, false, false, true, "remains unverified")]
    [InlineData("TLS1_2", false, false, true, false, "remains unverified")]
    public async Task Storage_tls_is_rendered_only_from_the_scoped_path_snapshot(
        string? value, bool stale, bool wrongProject, bool typedClaim, bool citesHop, string? rejection)
    {
        ScopeContext scope = CreateScope();
        Guid pathId = Guid.NewGuid(), resourceId = Guid.NewGuid(), rowId = Guid.NewGuid();
        SecurityEvidencePathRecord path = CreatePath(pathId, PathConfidenceBand.Probable);
        InMemoryPathRepository paths = new();
        paths.StoredPaths.Add(path);
        paths.StoredHops.Add(CreateHop(pathId, 1, "evidence-1", resourceId));

        string modelJson = BuildPathExplanationLlmJson(
            pathId, citesHop ? ["evidence-1"] : [$"path:{pathId:D}"],
            "Minimum TLS is 1.2 and the asset is unreachable.");
        if (typedClaim)
            modelJson = modelJson.Insert(modelJson.IndexOf('{') + 1, "\"storageMinimumTls12HopOrdinal\":1,");
        Mock<IAgentCompletionClient> llm = new();
        llm.Setup(client => client.CompleteJsonAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int?>(),
                It.IsAny<float?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(modelJson);

        DateTime captured = DateTime.UtcNow.AddHours(stale ? -25 : -1);
        Mock<IAzureInventorySnapshotRepository> snapshots = new();
        snapshots.Setup(repo => repo.TryGetBySnapshotIdAsync(scope, path.SnapshotId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AzureInventorySnapshotRecord
            {
                SnapshotId = path.SnapshotId, TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId,
                ProjectId = wrongProject ? Guid.NewGuid() : scope.ProjectId,
                CaptureStatus = AzureInventoryCaptureStatus.Succeeded, CapturedUtc = captured,
            });
        IReadOnlyList<AzureInventoryResourceRecord> resources = [new()
        {
            SnapshotId = path.SnapshotId, TenantId = scope.TenantId, CloudResourceId = resourceId, ResourceRowId = rowId,
            ResourceType = "Microsoft.Storage/storageAccounts",
        }];
        IReadOnlyList<AzureInventoryResourcePropertyReadModel> properties = [new()
        {
            ResourceRowId = rowId, PropertyKey = "properties.minimumTlsVersion", PropertyValue = value,
        }];
        snapshots.Setup(repo => repo.ListResourcesAndPropertiesByCloudResourceIdsAsync(
                scope, path.SnapshotId, It.Is<IReadOnlyList<Guid>>(ids => ids.Count == 1 && ids[0] == resourceId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((resources, properties));

        CapturingExplanationRepository persisted = new();
        var sut = CreateSut(paths, persisted, llm.Object, CreatePassthroughRedactor(), snapshots: snapshots.Object);
        var result = await sut.TryBuildExplanationAsync(scope, pathId, useSimulator: false, allowInsufficientEvidence: false);

        result.Succeeded.Should().BeTrue();
        var explanation = persisted.LastInserted!;
        explanation.ProvenanceKind.Should().Be(ProvenanceKind.DeterministicInference);
        explanation.ExecutiveSummary.Should().NotContain("the asset is unreachable");
        var probe = Assert.IsType<InventoryFalsificationProbe>(explanation.InventoryFalsification);
        InventoryFalsificationOutcome expected = rejection is null
            ? InventoryFalsificationOutcome.SurvivedWithinTestedScope
            : rejection == "contradicts" ? InventoryFalsificationOutcome.Refuted
                : !typedClaim || !citesHop ? InventoryFalsificationOutcome.HumanReviewRequired
                    : InventoryFalsificationOutcome.Untestable;
        probe.Outcome.Should().Be(expected);
        probe.IsValidForScope(scope.TenantId, scope.WorkspaceId, scope.ProjectId, path.SnapshotId).Should().BeTrue();
        if (expected is InventoryFalsificationOutcome.SurvivedWithinTestedScope or InventoryFalsificationOutcome.Refuted)
        {
            var proof = Assert.IsType<StorageMinimumTlsVerification>(probe.StorageMinimumTls);
            proof.CloudResourceId.Should().Be(resourceId);
            proof.ResourceRowId.Should().Be(rowId);
            proof.CapturedUtc.Should().Be(captured);
            proof.ObservedVersion.Should().Be(rejection is null ? "1.2" : "1.1");
            probe.HasBoundMinimumTlsProof(scope.TenantId, scope.WorkspaceId, Guid.NewGuid(), path.SnapshotId)
                .Should().BeFalse();
        }
        else
        {
            probe.StorageMinimumTls.Should().BeNull();
        }

        if (rejection is null)
        {
            explanation.ModelOutputRejection.Should().BeNull();
            explanation.ExecutiveSummary.Should().Contain("has configured minimum TLS 1.2")
                .And.Contain(StorageMinimumTlsVerification.VerifierVersion)
                .And.Contain(path.SnapshotId.ToString("D"))
                .And.Contain(rowId.ToString("D"))
                .And.Contain("Live protocol enforcement was not tested.");
        }
        else
        {
            explanation.ModelOutputRejection.Should().Contain(rejection);
            explanation.ExecutiveSummary.Should().NotContain("has configured minimum TLS 1.2");
        }

        if (stale || wrongProject || !typedClaim || !citesHop)
            snapshots.Verify(repo => repo.ListResourcesAndPropertiesByCloudResourceIdsAsync(
                It.IsAny<ScopeContext>(), It.IsAny<Guid>(), It.IsAny<IReadOnlyList<Guid>>(), It.IsAny<CancellationToken>()),
                Times.Never);
    }

    [Theory]
    [InlineData("false", false, false, true, true, null)]
    [InlineData("true", false, false, true, true, "Refuted")]
    [InlineData(null, false, false, true, true, "Untestable")]
    [InlineData("unknown", false, false, true, true, "Untestable")]
    [InlineData("false", true, false, true, true, "Untestable")]
    [InlineData("false", false, true, true, true, "Untestable")]
    [InlineData("false", false, false, false, true, "Human review")]
    [InlineData("false", false, false, true, false, "Human review")]
    public async Task Storage_shared_key_claim_is_never_published_without_explicit_scoped_evidence(
        string? value, bool stale, bool wrongProject, bool typedClaim, bool citesHop, string? rejection)
    {
        ScopeContext scope = CreateScope();
        Guid pathId = Guid.NewGuid(), resourceId = Guid.NewGuid(), rowId = Guid.NewGuid();
        SecurityEvidencePathRecord path = CreatePath(pathId, PathConfidenceBand.Probable);
        InMemoryPathRepository paths = new();
        paths.StoredPaths.Add(path);
        paths.StoredHops.Add(CreateHop(pathId, 1, "evidence-1", resourceId));

        string modelJson = BuildPathExplanationLlmJson(
            pathId, citesHop ? ["evidence-1"] : [$"path:{pathId:D}"],
            "Shared Key access is disabled and the asset is unreachable.");
        if (typedClaim)
            modelJson = modelJson.Insert(modelJson.IndexOf('{') + 1, "\"storageSharedKeyAccessDisabledHopOrdinal\":1,");
        Mock<IAgentCompletionClient> llm = new();
        llm.Setup(client => client.CompleteJsonAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int?>(),
                It.IsAny<float?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(modelJson);

        DateTime captured = DateTime.UtcNow.AddHours(stale ? -25 : -1);
        Mock<IAzureInventorySnapshotRepository> snapshots = new();
        snapshots.Setup(repo => repo.TryGetBySnapshotIdAsync(scope, path.SnapshotId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AzureInventorySnapshotRecord
            {
                SnapshotId = path.SnapshotId, TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId,
                ProjectId = wrongProject ? Guid.NewGuid() : scope.ProjectId,
                CaptureStatus = AzureInventoryCaptureStatus.Succeeded, CapturedUtc = captured,
            });
        IReadOnlyList<AzureInventoryResourceRecord> resources = [new()
        {
            SnapshotId = path.SnapshotId, TenantId = scope.TenantId, CloudResourceId = resourceId, ResourceRowId = rowId,
            ResourceType = "Microsoft.Storage/storageAccounts",
        }];
        IReadOnlyList<AzureInventoryResourcePropertyReadModel> properties = [new()
        {
            ResourceRowId = rowId, PropertyKey = "properties.allowSharedKeyAccess", PropertyValue = value,
        }];
        snapshots.Setup(repo => repo.ListResourcesAndPropertiesByCloudResourceIdsAsync(
                scope, path.SnapshotId, It.Is<IReadOnlyList<Guid>>(ids => ids.Count == 1 && ids[0] == resourceId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((resources, properties));

        CapturingExplanationRepository persisted = new();
        var sut = CreateSut(paths, persisted, llm.Object, CreatePassthroughRedactor(), snapshots: snapshots.Object);
        var result = await sut.TryBuildExplanationAsync(scope, pathId, useSimulator: false, allowInsufficientEvidence: false);

        result.Succeeded.Should().BeTrue();
        var explanation = persisted.LastInserted!;
        explanation.ProvenanceKind.Should().Be(ProvenanceKind.DeterministicInference);
        explanation.ExecutiveSummary.Should().NotContain("the asset is unreachable");
        var probe = Assert.IsType<InventoryFalsificationProbe>(explanation.InventoryFalsification);
        if (rejection is null || rejection == "Refuted")
        {
            var proof = Assert.IsType<StorageSharedKeyVerification>(probe.StorageSharedKeyAccess);
            proof.VerifierVersion.Should().Be(StorageSharedKeyVerification.CurrentVerifierVersion);
            proof.ResourceRowId.Should().Be(rowId);
            proof.CapturedUtc.Should().Be(captured);
            proof.ObservedEnabled.Should().Be(rejection == "Refuted");
            var exported = System.Text.Json.JsonSerializer.Deserialize<InventoryFalsificationProbe>(
                System.Text.Json.JsonSerializer.Serialize(probe));
            exported.Should().Be(probe);
            probe.HasBoundSharedKeyProof(scope.TenantId, scope.WorkspaceId, scope.ProjectId, path.SnapshotId)
                .Should().BeTrue();
            probe.HasBoundSharedKeyProof(scope.TenantId, scope.WorkspaceId, Guid.NewGuid(), path.SnapshotId)
                .Should().BeFalse();
        }
        else
        {
            probe.Outcome.Should().Be(rejection == "Human review"
                ? InventoryFalsificationOutcome.HumanReviewRequired : InventoryFalsificationOutcome.Untestable);
            probe.StorageSharedKeyAccess.Should().BeNull();
        }

        if (rejection is null)
        {
            explanation.ModelOutputRejection.Should().BeNull();
            explanation.ExecutiveSummary.Should().Contain("records allowSharedKeyAccess=false")
                .And.Contain("azure-inventory-storage-shared-key-access/1")
                .And.Contain(path.SnapshotId.ToString("D"))
                .And.Contain(rowId.ToString("D"))
                .And.Contain("Live authentication was not tested.");
        }
        else
        {
            explanation.ModelOutputRejection.Should().Contain(rejection);
            explanation.ExecutiveSummary.Should().NotContain("records allowSharedKeyAccess=false");
        }

        if (stale || wrongProject || !typedClaim || !citesHop)
            snapshots.Verify(repo => repo.ListResourcesAndPropertiesByCloudResourceIdsAsync(
                It.IsAny<ScopeContext>(), It.IsAny<Guid>(), It.IsAny<IReadOnlyList<Guid>>(), It.IsAny<CancellationToken>()),
                Times.Never);
    }

    [Fact]
    public async Task TryBuildExplanationAsync_rejected_model_output_falls_back_to_stored_path()
    {
        Guid pathId = Guid.NewGuid();
        ScopeContext scope = CreateScope();

        InMemoryPathRepository pathRepository = new();
        pathRepository.StoredPaths.Add(CreatePath(pathId, PathConfidenceBand.Probable));
        pathRepository.StoredHops.Add(CreateHop(pathId, 1, "evidence-1"));

        Mock<IAgentCompletionClient> llm = new();
        llm
            .Setup(client => client.CompleteJsonAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<int?>(),
                It.IsAny<float?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(ReadFixture("path-explanation-invented-arm.json", pathId));

        CapturingExplanationRepository explanationRepository = new();
        SecurityEvidencePathExplanationService sut = CreateSut(
            pathRepository,
            explanationRepository,
            llm.Object,
            CreatePassthroughRedactor());

        SecurityEvidencePathExplanationResult result = await sut.TryBuildExplanationAsync(
            scope,
            pathId,
            useSimulator: false,
            allowInsufficientEvidence: false);

        result.Succeeded.Should().BeTrue();
        result.Explanation.Should().NotBeNull();
        result.Explanation!.ProvenanceKind.Should().Be(ProvenanceKind.DeterministicInference);
        result.Explanation.SimulatorLabel.Should().Be(SecurityEvidencePathExplanationBuilder.SimulatorLabel);
        result.Explanation.ModelOutputRejection.Should().NotBeNullOrWhiteSpace();
        result.Explanation.CitedEvidenceRefs.Should().OnlyContain(
            reference => reference == $"path:{pathId:D}" || reference == "evidence-1");
        explanationRepository.LastInserted!.ModelOutputRejection.Should().NotBeNullOrWhiteSpace();
        llm.Verify(
            client => client.CompleteJsonAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<int?>(),
                It.IsAny<float?>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task TryBuildExplanationAsync_completion_failure_falls_back_to_stored_path()
    {
        Guid pathId = Guid.NewGuid();
        ScopeContext scope = CreateScope();

        InMemoryPathRepository pathRepository = new();
        pathRepository.StoredPaths.Add(CreatePath(pathId, PathConfidenceBand.Probable));
        pathRepository.StoredHops.Add(CreateHop(pathId, 1, "evidence-1"));

        Mock<IAgentCompletionClient> llm = new();
        llm
            .Setup(client => client.CompleteJsonAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<int?>(),
                It.IsAny<float?>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("provider unavailable"));

        SecurityEvidencePathExplanationService sut = CreateSut(
            pathRepository,
            new CapturingExplanationRepository(),
            llm.Object,
            CreatePassthroughRedactor());

        SecurityEvidencePathExplanationResult result = await sut.TryBuildExplanationAsync(
            scope,
            pathId,
            useSimulator: false,
            allowInsufficientEvidence: false);

        result.Succeeded.Should().BeTrue();
        result.ErrorMessage.Should().BeNull();
        result.Explanation!.ProvenanceKind.Should().Be(ProvenanceKind.DeterministicInference);
        result.Explanation.ModelOutputRejection.Should().Contain("Model completion failed");
        result.Explanation.SimulatorLabel.Should().Be(SecurityEvidencePathExplanationBuilder.SimulatorLabel);
    }

    [Fact]
    public void TryParseLlmResponse_rejects_unknown_arm_ids()
    {
        const string KnownArm =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa1";
        const string UnknownArm =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/unknown";

        HashSet<string> allowedArmIds = new(StringComparer.OrdinalIgnoreCase)
        {
            ArmResourceIdNormalizer.Normalize(KnownArm),
        };

        string llmJson =
            $$"""
              {
                "executiveSummary": "Path reaches {{KnownArm}} and also {{UnknownArm}}.",
                "businessImpactHypotheses": [],
                "proposedRemediation": {
                  "recommendedChange": "Fix exposure",
                  "recommendedChangeSource": "WeakestHop",
                  "verificationQueries": [],
                  "preconditions": []
                },
                "citedEvidenceRefs": ["evidence-1"]
              }
              """;

        bool parsed = SecurityEvidencePathExplanationBuilder.TryParseLlmResponse(
            llmJson,
            ["evidence-1"],
            allowedArmIds,
            out _,
            out string? rejectionReason);

        parsed.Should().BeFalse();
        rejectionReason.Should().Contain("uncited ARM");
    }

    [Fact]
    public void TryParseLlmResponse_rejects_unknown_hop_evidence_ref()
    {
        Guid pathId = Guid.NewGuid();
        string llmJson = BuildPathExplanationLlmJson(
            pathId,
            ["evidence-not-on-path"],
            "Summary for unknown hop.");

        bool parsed = SecurityEvidencePathExplanationBuilder.TryParseLlmResponse(
            llmJson,
            SecurityEvidencePathExplanationValidator.SelectAllowedEvidenceRefs(
                pathId,
                [CreateHop(pathId, 1, "evidence-1")]),
            SecurityEvidencePathExplanationValidator.CollectAllowedArmIds(
                [CreateHop(pathId, 1, "evidence-1")]),
            out _,
            out string? rejectionReason);

        parsed.Should().BeFalse();
        rejectionReason.Should().Contain("evidence-not-on-path");
    }

    [Fact]
    public void TryParseLlmResponse_rejects_swapped_path_id()
    {
        Guid pathId = Guid.NewGuid();
        Guid otherPathId = Guid.NewGuid();
        string llmJson = BuildPathExplanationLlmJson(
            pathId,
            [$"path:{otherPathId:D}"],
            "Summary cites another path id.");

        bool parsed = SecurityEvidencePathExplanationBuilder.TryParseLlmResponse(
            llmJson,
            SecurityEvidencePathExplanationValidator.SelectAllowedEvidenceRefs(
                pathId,
                [CreateHop(pathId, 1, "evidence-1")]),
            SecurityEvidencePathExplanationValidator.CollectAllowedArmIds(
                [CreateHop(pathId, 1, "evidence-1")]),
            out _,
            out string? rejectionReason);

        parsed.Should().BeFalse();
        rejectionReason.Should().Contain(otherPathId.ToString("D"));
    }

    [Fact]
    public void TryParseLlmResponse_rejects_unknown_cut_point_ref()
    {
        Guid pathId = Guid.NewGuid();
        Guid cutPointId = Guid.NewGuid();
        Guid unknownCutPointId = Guid.NewGuid();
        string llmJson = BuildPathExplanationLlmJson(
            pathId,
            [$"cut-point:{unknownCutPointId:D}"],
            "Summary cites an unknown cut point.");

        bool parsed = SecurityEvidencePathExplanationBuilder.TryParseLlmResponse(
            llmJson,
            SecurityEvidencePathExplanationValidator.SelectAllowedEvidenceRefs(
                pathId,
                [CreateHop(pathId, 1, "evidence-1")],
                [new SecurityEvidenceCutPointRecord { CutPointId = cutPointId, TenantId = TenantId }]),
            SecurityEvidencePathExplanationValidator.CollectAllowedArmIds(
                [CreateHop(pathId, 1, "evidence-1")]),
            out _,
            out string? rejectionReason);

        parsed.Should().BeFalse();
        rejectionReason.Should().Contain(unknownCutPointId.ToString("D"));
    }

    [Fact]
    public async Task TryBuildExplanationAsync_unknown_hop_citation_falls_back_to_stored_path()
    {
        await AssertRejectedCitationFallsBackAsync(["evidence-not-on-path"]);
    }

    [Fact]
    public async Task TryBuildExplanationAsync_swapped_path_id_falls_back_to_stored_path()
    {
        Guid pathId = Guid.NewGuid();
        Guid otherPathId = Guid.NewGuid();
        await AssertRejectedCitationFallsBackAsync([$"path:{otherPathId:D}"], pathId);
    }

    [Fact]
    public async Task TryBuildExplanationAsync_unknown_cut_point_falls_back_to_stored_path()
    {
        Guid pathId = Guid.NewGuid();
        Guid cutPointId = Guid.NewGuid();
        InMemoryCutPointRepository cutPoints = new();
        cutPoints.StoredCutPoints.Add(new SecurityEvidenceCutPointRecord
        {
            CutPointId = cutPointId,
            TenantId = TenantId,
        });

        await AssertRejectedCitationFallsBackAsync(
            [$"cut-point:{Guid.NewGuid():D}"],
            pathId,
            cutPoints);
    }

    [Fact]
    public void TrySanitizeArmReferences_strips_unknown_arm_ids()
    {
        const string KnownArm =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa1";
        const string UnknownArm =
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/unknown";

        HashSet<string> allowedArmIds = new(StringComparer.OrdinalIgnoreCase)
        {
            ArmResourceIdNormalizer.Normalize(KnownArm),
        };

        bool clean = SecurityEvidencePathExplanationValidator.TrySanitizeArmReferences(
            $"Route through {KnownArm} and {UnknownArm}",
            allowedArmIds,
            out string sanitizedText,
            out IReadOnlyList<string> removedArmIds);

        clean.Should().BeFalse();
        removedArmIds.Should().ContainSingle(item => item == UnknownArm);
        sanitizedText.Should().Contain(KnownArm);
        sanitizedText.Should().Contain("[uncited-resource]");
        sanitizedText.Should().NotContain(UnknownArm);
    }

    private static SecurityEvidencePathExplanationService CreateSut(
        ISecurityEvidencePathRepository pathRepository,
        ISecurityEvidencePathExplanationRepository explanationRepository,
        IAgentCompletionClient llm,
        IPromptRedactor promptRedactor,
        ISecurityEvidenceCutPointRepository? cutPointRepository = null,
        IAzureInventorySnapshotRepository? snapshots = null,
        ArchitectureIntelligencePipelineOptions? verificationOptions = null,
        TimeProvider? timeProvider = null,
        IIndependentProviderQualityObserver? qualityObserver = null,
        IAuditService? verificationAudit = null) =>
        new(
            pathRepository,
            cutPointRepository ?? new NoOpCutPointRepository(),
            explanationRepository,
            llm,
            promptRedactor,
            NullLogger<SecurityEvidencePathExplanationService>.Instance,
            snapshotRepository: snapshots,
            timeProvider: timeProvider,
            verificationOptions: Options.Create(verificationOptions ?? new()),
            costEstimator: Mock.Of<ILlmCostEstimator>(value =>
                value.EstimateUsd(It.IsAny<int>(), It.IsAny<int>(), 0, null, null) == 0.01m),
            qualityObserver: qualityObserver,
            verificationAudit: verificationAudit);

    private static string BuildPathExplanationLlmJson(
        Guid pathId,
        IReadOnlyList<string> citedEvidenceRefs,
        string executiveSummary)
    {
        string refsJson = string.Join(
            ", ",
            citedEvidenceRefs.Select(reference => $"\"{reference}\""));

        return $$"""
                   {
                     "executiveSummary": "{{executiveSummary}}",
                     "businessImpactHypotheses": [],
                     "proposedRemediation": {
                       "recommendedChange": "Fix exposure",
                       "recommendedChangeSource": "WeakestHop",
                       "verificationQueries": [],
                       "preconditions": []
                     },
                     "citedEvidenceRefs": [{{refsJson}}]
                   }
                   """;
    }

    private static async Task AssertRejectedCitationFallsBackAsync(
        IReadOnlyList<string> citedEvidenceRefs,
        Guid? pathIdOverride = null,
        ISecurityEvidenceCutPointRepository? cutPointRepository = null)
    {
        Guid pathId = pathIdOverride ?? Guid.NewGuid();
        ScopeContext scope = CreateScope();

        InMemoryPathRepository pathRepository = new();
        pathRepository.StoredPaths.Add(CreatePath(pathId, PathConfidenceBand.Probable));
        pathRepository.StoredHops.Add(CreateHop(pathId, 1, "evidence-1"));

        Mock<IAgentCompletionClient> llm = new();
        llm
            .Setup(client => client.CompleteJsonAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<int?>(),
                It.IsAny<float?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(BuildPathExplanationLlmJson(pathId, citedEvidenceRefs, "Rejected citation summary."));

        CapturingExplanationRepository explanationRepository = new();
        SecurityEvidencePathExplanationService sut = CreateSut(
            pathRepository,
            explanationRepository,
            llm.Object,
            CreatePassthroughRedactor(),
            cutPointRepository);

        SecurityEvidencePathExplanationResult result = await sut.TryBuildExplanationAsync(
            scope,
            pathId,
            useSimulator: false,
            allowInsufficientEvidence: false);

        result.Succeeded.Should().BeTrue();
        result.Explanation.Should().NotBeNull();
        result.Explanation!.ProvenanceKind.Should().Be(ProvenanceKind.DeterministicInference);
        result.Explanation.ModelOutputRejection.Should().NotBeNullOrWhiteSpace();
        result.Explanation.CitedEvidenceRefs.Should().OnlyContain(
            reference => reference == $"path:{pathId:D}"
                || reference == "evidence-1"
                || reference.StartsWith("cut-point:", StringComparison.OrdinalIgnoreCase));
        explanationRepository.LastInserted!.ModelOutputRejection.Should().NotBeNullOrWhiteSpace();
    }

    private static IPromptRedactor CreatePassthroughRedactor()
    {
        Mock<IPromptRedactor> redactor = new();
        redactor
            .Setup(item => item.Redact(It.IsAny<string?>()))
            .Returns((string? input) => new PromptRedactionOutcome(input ?? string.Empty, new Dictionary<string, int>()));
        return redactor.Object;
    }

    private static string ReadFixture(string fileName, Guid pathId) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures", "securenow", fileName))
            .Replace("{{PATH_ID}}", pathId.ToString("D"), StringComparison.Ordinal);

    private static ScopeContext CreateScope() =>
        new()
        {
            TenantId = TenantId,
            WorkspaceId = WorkspaceId,
            ProjectId = ProjectId,
        };

    private static SecurityEvidencePathRecord CreatePath(
        Guid pathId, PathConfidenceBand band, Guid? crownJewelAssertionId = null, PathKind pathKind = PathKind.Privilege) =>
        new()
        {
            PathId = pathId,
            TenantId = TenantId,
            WorkspaceId = WorkspaceId,
            ProjectId = ProjectId,
            SnapshotId = Guid.NewGuid(),
            PathKind = pathKind,
            PathConfidenceBand = band,
            CrownJewelAssertionId = crownJewelAssertionId,
            CanonicalHopHashSha256 = [1, 2, 3],
            WeakestHopOrdinal = 1,
            WeakestHopReason = "Role assignment inferred from tag metadata.",
            CreatedUtc = DateTime.UtcNow,
            UpdatedUtc = DateTime.UtcNow,
        };

    private static SecurityEvidencePathHopRecord CreateHop(
        Guid pathId, int hopOrdinal, string evidenceReference, Guid? resourceId = null) =>
        new()
        {
            HopRowId = Guid.NewGuid(),
            PathId = pathId,
            TenantId = TenantId,
            HopOrdinal = hopOrdinal,
            FromNodeId = "Internet",
            ToNodeId = "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa1",
            EdgeType = "RoleAssignment",
            ProvenanceKind = ProvenanceKind.DerivedFact,
            HopConfidenceBand = PathConfidenceBand.Possible,
            EvidenceReference = evidenceReference,
            CloudResourceId = resourceId,
        };

    private sealed class CapturingExplanationRepository : ISecurityEvidencePathExplanationRepository
    {

        public Task<IReadOnlyList<SecurityEvidencePathVerificationRecord>> ListLatestVerificationByPathsAsync(
            ScopeContext scope,
            Guid snapshotId,
            IReadOnlyList<Guid> pathIds,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult<IReadOnlyList<SecurityEvidencePathVerificationRecord>>([]);
        }

        public SecurityEvidencePathExplanationRecord? LastInserted
        {
            get;
            private set;
        }

        public Task InsertAsync(SecurityEvidencePathExplanationRecord record, CancellationToken cancellationToken = default)
        {
            LastInserted = record;
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<SecurityEvidencePathExplanationRecord>> ListByPathIdAsync(
            ScopeContext scope,
            Guid pathId,
            CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<SecurityEvidencePathExplanationRecord>>([]);
    }

    private sealed class InMemoryPathRepository : ISecurityEvidencePathRepository
    {
        public List<SecurityEvidencePathRecord> StoredPaths { get; } = [];

        public List<SecurityEvidencePathHopRecord> StoredHops { get; } = [];

        public Task<SecurityEvidencePathRecord?> TryGetByIdAsync(
            Guid tenantId,
            Guid pathId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(StoredPaths.FirstOrDefault(path => path.PathId == pathId && path.TenantId == tenantId));

        public Task<SecurityEvidencePathRecord?> TryGetByCanonicalHashAsync(
            Guid tenantId,
            Guid snapshotId,
            byte[] canonicalHopHashSha256,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<SecurityEvidencePathRecord?>(null);

        public Task<IReadOnlyList<SecurityEvidencePathHopRecord>> ListHopsByPathAsync(
            Guid tenantId,
            Guid pathId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<SecurityEvidencePathHopRecord>>(
                StoredHops.Where(hop => hop.PathId == pathId && hop.TenantId == tenantId).ToList());

        public Task<SecurityEvidencePathInsertResult> InsertIfNotExistsAsync(
            SecurityEvidencePathRecord pathHeader,
            IReadOnlyList<SecurityEvidencePathHopRecord> hops,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<(IReadOnlyList<SecurityEvidencePathRecord> Items, int TotalCount)> ListPagedAsync(
            Guid tenantId,
            Guid workspaceId,
            Guid projectId,
            SecurityEvidencePathListFilter filter,
            int page,
            int pageSize,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<SecurityEvidencePathRecord>> ListBySnapshotAsync(
            ProjectSnapshotScopeKey scope,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    private sealed class NoOpCutPointRepository : ISecurityEvidenceCutPointRepository
    {
        public Task<IReadOnlyList<SecurityEvidenceCutPointRecord>> ListBySnapshotAsync(
            ProjectSnapshotScopeKey scope,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<SecurityEvidenceCutPointRecord>>([]);

        public Task<IReadOnlyList<SecurityEvidenceCutPointRecord>> ListByPathIdAsync(
            Guid tenantId,
            Guid pathId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<SecurityEvidenceCutPointRecord>>([]);

        public Task ReplaceCutPointsForSnapshotAsync(
            Guid tenantId,
            Guid snapshotId,
            IReadOnlyList<SecurityEvidenceCutPointRecord> cutPoints,
            CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

    private sealed class InMemoryCutPointRepository : ISecurityEvidenceCutPointRepository
    {
        public List<SecurityEvidenceCutPointRecord> StoredCutPoints { get; } = [];

        public Task<IReadOnlyList<SecurityEvidenceCutPointRecord>> ListBySnapshotAsync(
            ProjectSnapshotScopeKey scope,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<SecurityEvidenceCutPointRecord>>(
                StoredCutPoints.Where(cutPoint => cutPoint.SnapshotId == scope.SnapshotId).ToList());

        public Task<IReadOnlyList<SecurityEvidenceCutPointRecord>> ListByPathIdAsync(
            Guid tenantId,
            Guid pathId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<SecurityEvidenceCutPointRecord>>(
                StoredCutPoints.Where(cutPoint => cutPoint.TenantId == tenantId).ToList());

        public Task ReplaceCutPointsForSnapshotAsync(
            Guid tenantId,
            Guid snapshotId,
            IReadOnlyList<SecurityEvidenceCutPointRecord> cutPoints,
            CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }
}
