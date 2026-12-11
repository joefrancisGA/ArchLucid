using System.Text.Json;

using ArchLucid.AgentRuntime;
using ArchLucid.Application.Agents.Evidence;
using ArchLucid.Application.Architecture;
using ArchLucid.Application.ArchitectureIntelligence;
using ArchLucid.Application.Common;
using ArchLucid.Application.Findings;
using ArchLucid.Application.Integrations.Itsm.Outbound;
using ArchLucid.Application.Runs.Query.Stages;
using ArchLucid.Contracts.Agents;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Requests;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Decisioning.Findings;
using ArchLucid.Decisioning.Findings.Factories;
using ArchLucid.Decisioning.Services;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Findings;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Serialization;

using FluentAssertions;

using Moq;

namespace ArchLucid.Application.Tests.Agents.Evidence;

[Trait("Category", "Unit")]
public sealed partial class AgentInventoryFindingAuthorityTests
{
    [Theory]
    [InlineData(AgentInventoryClaimKind.StorageMinimumTls12, "minimumTlsVersion", "TLS1_2", true)]
    [InlineData(AgentInventoryClaimKind.StorageMinimumTls12, "minimumTlsVersion", "TLS1_0", false)]
    [InlineData(AgentInventoryClaimKind.PublicNetworkAccessDisabled, "publicNetworkAccess", "Disabled", true)]
    [InlineData(AgentInventoryClaimKind.PublicNetworkAccessDisabled, "publicNetworkAccess", "Enabled", false)]
    [InlineData(AgentInventoryClaimKind.StorageSharedKeyAccessDisabled, "allowSharedKeyAccess", "false", true)]
    [InlineData(AgentInventoryClaimKind.StorageSharedKeyAccessDisabled, "allowSharedKeyAccess", "true", false)]
    public async Task Parsed_candidate_requires_an_actual_scoped_observation(
        AgentInventoryClaimKind kind, string key, string value, bool confirmed)
    {
        var fixture = new Fixture(key, value);
        AgentResult result = fixture.Parse(kind);
        ArchitectureFinding candidate = result.Findings.Should().ContainSingle().Which;
        candidate.InventoryClaim.Should().Be(new AgentInventoryFindingClaim(kind, fixture.Resource));
        candidate.InventoryVerification.Should().BeNull();
        DecisionGradeFindingExportFilter.IsVerifiedAgentFindingForExport(candidate, fixture.Run, fixture.Scope).Should().BeFalse();
        RunFindingsCsvExportStage.PrepareAuthorizedFindingRows(
            new ArchitectureRunDetail { Results = [result] }, fixture.Run, fixture.Scope)
            .Results.Should().ContainSingle().Which.Findings.Should().BeEmpty();
        result.Findings.Should().ContainSingle();

        await fixture.EnrichAsync(result);

        if (!confirmed)
        {
            result.Findings.Should().BeEmpty();
            result.WithheldFindings.Should().ContainSingle().Which.Reason.Should().Be(WithheldFindingReasons.IndependentFactContradicted);
            result.WithheldFindings[0].Title.Should().StartWith("Inventory records");
            return;
        }

        result.WithheldFindings.Should().BeEmpty();
        AgentResult restored = JsonSerializer.Deserialize<AgentResult>(JsonSerializer.Serialize(result, ContractJson.Default),
            AgentResultJsonSerialization.DeserializeOptions)!;
        ArchitectureFinding observed = restored.Findings.Should().ContainSingle().Which;
        observed.InventoryVerification.Should().NotBeNull();
        RunFindingsCsvExportStage.PrepareAuthorizedFindingRows(
            new ArchitectureRunDetail { Results = [restored] }, fixture.Run, fixture.Scope)
            .Results.Should().ContainSingle().Which.Findings.Should().ContainSingle();
        observed.Message.Should().Be(observed.InventoryClaim!.VerifiedStatement);
        observed.PolicyRuleId.Should().BeNull();
        observed.EnforcementTier.Should().Be(FindingEnforcementTier.Advisory);

        Finding product = FindingFactory.CreateFromAgentArchitectureFinding(observed, restored);
        AuthorityFindingAuthorityGate.IsExcludedFromAuthoritySnapshotMerge(product).Should().BeFalse();
        var snapshot = new FindingsSnapshot
        {
            RunId = fixture.Run,
            Findings = [new Finding { FindingId = "deterministic-control", FindingType = "TypedEngineControl" }],
        };
        FindingsSnapshotAuthorityMerger.MergeAdditionalFindings(snapshot, [product], TimeProvider.System);
        snapshot.Findings.Should().HaveCount(2);
        snapshot.Findings.Should().Contain(finding => finding.FindingType == "TypedEngineControl");
        snapshot.Findings.Should().Contain(finding => finding.Properties.ContainsKey(AgentInventoryFindingReceipt.PropertyKey));

        DecisionGradeFindingExportFilter.IsDecisionGradeForExport(product).Should().BeTrue();
        DecisionGradeFindingProvenanceValidator.GetViolation(product).Should().BeNull();
        var inspect = new FindingInspectResponse
        {
            RunId = fixture.Run,
            FindingType = "AgentArchitectureFinding-Critic",
            DecisionRuleId = "a-run-level-rule",
            TypedPayload = JsonSerializer.Deserialize<JsonElement>(FindingPayloadJsonCodec.SerializePayload(product.Payload)!),
        };
        ItsmFindingAuthorityPayloadMapper.AllowsAgentInventoryExport(inspect, fixture.Scope).Should().BeTrue();
        ItsmFindingAuthorityPayloadMapper.AllowsAgentInventoryExport(
            new FindingInspectResponse { RunId = fixture.Run, FindingType = "AgentArchitectureFinding-Critic" },
            fixture.Scope).Should().BeFalse();
        ItsmFindingAuthorityPayloadMapper.AllowsAgentInventoryExport(inspect,
            new ScopeContext { TenantId = fixture.Scope.TenantId, WorkspaceId = fixture.Scope.WorkspaceId,
                ProjectId = Guid.NewGuid() }).Should().BeFalse();

        (await fixture.CommitAsync(product)).Should().BeEmpty();
        fixture.Shares.SetupShare(false);
        (await fixture.CommitAsync(product)).Should().ContainSingle();

        // A cached or alternate-path mapping cannot publish the same receipt as a different run.
        restored.RunId = Guid.NewGuid().ToString("D");
        Finding replay = FindingFactory.CreateFromAgentArchitectureFinding(observed, restored);
        AuthorityFindingAuthorityGate.IsExcludedFromAuthoritySnapshotMerge(replay).Should().BeTrue();
        DecisionGradeFindingExportFilter.IsDecisionGradeForExport(replay).Should().BeFalse();
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("stale")]
    [InlineData("foreign")]
    [InlineData("revoked")]
    [InlineData("wrong-run")]
    [InlineData("new-binding")]
    [InlineData("unsupported")]
    public async Task Unprovable_inputs_are_preserved_in_the_review_lane(string scenario)
    {
        var fixture = new Fixture("minimumTlsVersion", scenario == "missing" ? null : "TLS1_2",
            stale: scenario == "stale", foreign: scenario == "foreign");
        if (scenario == "revoked")
            fixture.Shares.SetupShare(false);
        if (scenario == "new-binding")
            fixture.Bindings.Setup(x => x.TryGetBindingAsync(It.IsAny<ScopeContext>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ArchitectureInventoryBindingResponse { ArchitectureId = fixture.Architecture, IsBound = true, SnapshotId = Guid.NewGuid() });
        AgentResult result = fixture.Parse(scenario == "unsupported"
            ? AgentInventoryClaimKind.Unspecified : AgentInventoryClaimKind.StorageMinimumTls12);
        if (scenario == "wrong-run")
            result.RunId = Guid.NewGuid().ToString("D");

        await fixture.EnrichAsync(result);

        result.Findings.Should().BeEmpty();
        result.WithheldFindings.Should().ContainSingle().Which.Reason.Should().Be(WithheldFindingReasons.IndependentFactUnverified);
        if (scenario is "wrong-run" or "unsupported")
            fixture.Snapshots.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("Disabled", null, null)]
    [InlineData(null, null, WithheldFindingReasons.IndependentFactUnverified)]
    [InlineData("Enabled", null, WithheldFindingReasons.IndependentFactContradicted)]
    [InlineData("Disabled", "Enabled", WithheldFindingReasons.IndependentFactUnverified)]
    [InlineData("Enabled", "Disabled", WithheldFindingReasons.IndependentFactUnverified)]
    public async Task Identical_confident_network_claim_is_exported_only_with_unambiguous_scoped_evidence(
        string? recordedSetting, string? competingSetting, string? expectedHold)
    {
        var fixture = new Fixture("publicNetworkAccess", recordedSetting, competingSetting: competingSetting);
        AgentResult result = fixture.Parse(AgentInventoryClaimKind.PublicNetworkAccessDisabled);
        ArchitectureFinding proposed = result.Findings.Should().ContainSingle().Which;
        const string UnverifiedClaim = "The control holds and no external access is possible";
        result.Confidence.Should().Be(1);
        proposed.Message.Should().Be(UnverifiedClaim);

        await fixture.EnrichAsync(result);

        AgentResult stored = JsonSerializer.Deserialize<AgentResult>(JsonSerializer.Serialize(result, ContractJson.Default),
            AgentResultJsonSerialization.DeserializeOptions)!;
        var export = RunFindingsCsvExportStage.PrepareTemporalBoundRows(
            new ArchitectureRunDetail { Results = [stored] }, [], fixture.Run, fixture.Scope);
        string csv = export.Render();

        csv.Should().NotContain(UnverifiedClaim);
        if (expectedHold is null)
        {
            stored.WithheldFindings.Should().BeEmpty();
            export.FindingCount.Should().Be(1);
            csv.Should().Contain(
                $"The inventory snapshot records publicNetworkAccess disabled for Azure resource {fixture.Resource:D}.");
        }
        else
        {
            stored.Findings.Should().BeEmpty();
            var held = stored.WithheldFindings.Should().ContainSingle().Which;
            held.Reason.Should().Be(expectedHold);
            if (expectedHold == WithheldFindingReasons.IndependentFactContradicted)
                held.Title.Should().StartWith("Inventory records publicNetworkAccess enabled.");
            export.FindingCount.Should().Be(0);
            csv.Should().NotContain(fixture.Resource.ToString("D"));
        }
    }

    private sealed class Fixture
    {
        internal ScopeContext Scope { get; } = new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        internal Guid Run { get; } = Guid.NewGuid();
        internal Guid Architecture { get; } = Guid.NewGuid();
        internal Guid Resource { get; } = Guid.NewGuid();
        internal Mock<IAzureInventorySnapshotRepository> Snapshots { get; } = new();
        internal Mock<IArchitectureInventoryBindingService> Bindings { get; } = new();
        internal ShareFixture Shares { get; }
        private readonly AgentInventoryFindingVerifier _verifier;

        internal Fixture(string key, string? value, bool stale = false, bool foreign = false,
            string? competingSetting = null)
        {
            Guid snapshot = Guid.NewGuid(), row = Guid.NewGuid();
            var scopes = new Mock<IScopeContextProvider>();
            scopes.Setup(x => x.GetCurrentScope()).Returns(Scope);
            var actor = new Mock<IActorContext>();
            actor.Setup(x => x.GetActorId()).Returns("reviewer");
            var runs = new Mock<IRunRepository>();
            runs.Setup(x => x.GetByIdAsync(It.IsAny<ScopeContext>(), Run, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new RunRecord { RunId = Run, ArchitectureId = Architecture, TenantId = Scope.TenantId,
                    WorkspaceId = Scope.WorkspaceId, ScopeProjectId = Scope.ProjectId });
            Shares = new ShareFixture(Architecture);
            Shares.SetupShare(true);
            Bindings.Setup(x => x.TryGetBindingAsync(It.IsAny<ScopeContext>(), Architecture, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ArchitectureInventoryBindingResponse { ArchitectureId = Architecture, SnapshotId = snapshot, IsBound = true });
            Snapshots.Setup(x => x.TryGetBySnapshotIdAsync(It.IsAny<ScopeContext>(), snapshot, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new AzureInventorySnapshotRecord
                {
                    SnapshotId = snapshot, TenantId = Scope.TenantId, WorkspaceId = Scope.WorkspaceId,
                    ProjectId = foreign ? Guid.NewGuid() : Scope.ProjectId,
                    CaptureStatus = AzureInventoryCaptureStatus.Succeeded, CapturedUtc = DateTime.UtcNow.AddHours(stale ? -25 : -1),
                });
            IReadOnlyList<AzureInventoryResourceRecord> resources = [
                new() { SnapshotId = snapshot, TenantId = Scope.TenantId, ResourceRowId = row,
                    CloudResourceId = Resource, ResourceType = "Microsoft.Storage/storageAccounts" }];
            List<AzureInventoryResourcePropertyReadModel> properties = value is null ? [] :
                [new() { ResourceRowId = row, PropertyKey = key, PropertyValue = value }];
            if (competingSetting is not null)
                properties.Add(new() { ResourceRowId = row, PropertyKey = "properties.publicNetworkAccess",
                    PropertyValue = competingSetting });
            Snapshots.Setup(x => x.ListResourcesAndPropertiesByCloudResourceIdsAsync(It.IsAny<ScopeContext>(), snapshot,
                    It.Is<IReadOnlyList<Guid>>(ids => ids.Count == 1 && ids[0] == Resource), It.IsAny<CancellationToken>()))
                .ReturnsAsync((resources, properties));
            var inventory = new ScopedPublicNetworkAccessVerifier(scopes.Object, actor.Object, runs.Object,
                Shares.Mock.Object, Bindings.Object, Snapshots.Object);
            _verifier = new AgentInventoryFindingVerifier(inventory, scopes.Object);
        }

        internal AgentResult Parse(AgentInventoryClaimKind kind)
        {
            string json = $$"""
                {
                  "resultId": "agent-receipt-result", "taskId": "task-1", "runId": "{{Run:D}}", "agentType": "Critic",
                  "claims": ["Design requirement says minimum TLS should be 1.2"], "evidenceRefs": ["doc:design.md#L12"], "confidence": 1,
                  "findings": [{
                    "findingId": "candidate", "sourceAgent": "Critic", "severity": "Critical", "enforcementTier": "PolicyViolation",
                    "category": "Compliance", "message": "The control holds and no external access is possible",
                    "classification": "DecisionGradeFinding", "evidenceRefs": ["doc:design.md#L12"],
                    "policyRuleId": "purported-policy", "inventoryClaim": {"kind":"{{kind}}","cloudResourceId":"{{Resource:D}}"},
                    "inventoryVerification": {"version":"agent-inventory-finding/1"}
                  }]
                }
                """;
            return new AgentResultParser().ParseAndValidate(json, Run.ToString("D"), "task-1", AgentType.Critic);
        }

        internal Task EnrichAsync(AgentResult result) =>
            new AgentArchitectureFindingEmissionEnricher(_verifier).EnrichAsync(Run.ToString("D"),
                new ArchitectureRequest(), new AgentEvidencePackage { RunId = Run.ToString("N") }, [result]);

        internal Task<IReadOnlyList<string>> CommitAsync(Finding finding) =>
            AgentInventoryCommitVerification.GetBlockingReasonsAsync([finding], Run.ToString("D"), Scope, _verifier, CancellationToken.None);
    }

    private sealed class ShareFixture(Guid architecture)
    {
        internal Mock<IArchitectureShareAccessService> Mock { get; } = new();

        internal void SetupShare(bool allowed) =>
            Mock.Setup(x => x.EvaluateAsync(It.IsAny<ScopeContext>(), architecture, "reviewer", true, false, false,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ArchitectureShareAccessEvaluation { ArchitectureFound = true, CanRead = allowed });
    }
}
