using System.Text.Json.Nodes;

using ArchLucid.Application.Analysis;
using ArchLucid.Application.Evidence;
using ArchLucid.Application.Runs;
using ArchLucid.Application.Runs.Orchestration;
using ArchLucid.Application.Runs.Orchestration.Execute;
using ArchLucid.Contracts.Agents;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Compliance;
using ArchLucid.Contracts.Metadata;
using ArchLucid.Contracts.Requests;
using ArchLucid.Core.Governance.PolicyPacks;
using ArchLucid.Core.Governance.PolicyPacks.CuratedRules;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Persistence.Coordination.Compliance;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;

using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.Application.Tests.Runs.Orchestration.Execute;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class ProviderSpecificPolicyReviewTests
{
    private const string CuratedJson = """
        {
          "schemaVersion": 1,
          "kind": "archlucid.policyPack.curatedRules.v1",
          "pack": { "name": "Fixture review policy", "version": "1.0.0" },
          "rules": [
            {
              "id": "azure-label", "title": "Azure inventory label",
              "description": "Check the inventory label for an Azure sample.",
              "severity": "Low", "remediationGuidance": "Review the sample label.",
              "evidenceHints": ["Fixture inventory label"],
              "applicabilityConditions": { "cloudProvider": ["Azure"] }
            },
            {
              "id": "aws-label", "title": "AWS inventory label",
              "description": "Check the inventory label for an AWS sample.",
              "severity": "Low", "remediationGuidance": "Review the sample label.",
              "evidenceHints": ["Fixture inventory label"],
              "applicabilityConditions": { "cloudProvider": ["Aws"] }
            },
            {
              "id": "shared-label", "title": "Shared inventory label",
              "description": "Check the inventory label for supported samples.",
              "severity": "Low", "remediationGuidance": "Review the sample label.",
              "evidenceHints": ["Fixture inventory label"],
              "applicabilityConditions": { "cloudProvider": ["Azure", "Aws"] }
            }
          ]
        }
        """;

    [Theory]
    [InlineData(CloudProvider.Azure, false, "azure-label")]
    [InlineData(CloudProvider.Aws, false, "aws-label")]
    [InlineData(CloudProvider.Gcp, false, null)]
    [InlineData(CloudProvider.Azure, true, "azure-label")]
    [InlineData(CloudProvider.Aws, true, "aws-label")]
    [InlineData(CloudProvider.Gcp, true, null)]
    public async Task Validated_curated_provider_rules_reach_preparation_and_review(
        CloudProvider cloud, bool focusedPilot, string? providerRule)
    {
        JsonObject document = JsonNode.Parse(CuratedJson)!.AsObject();
        CuratedRulesDocumentValidationResult validation = new CuratedRulesDocumentValidationService().Validate(document);
        Assert.Empty(validation.Errors);

        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid(),
        };
        Mock<IScopeContextProvider> scopes = new(MockBehavior.Strict);
        scopes.Setup(s => s.GetCurrentScope()).Returns(scope);
        ComplianceRulePack baseline = new()
        {
            RulePackId = "fixture-pack", Name = "Fixture pack", Version = "1.0.0",
            RulePackHash = "fixture-hash", SourcePath = "fixture.json",
            Rules = [new ComplianceRule { RuleId = "all-providers", Priority = "P1" }],
        };
        Mock<IComplianceRulePackLoader> loader = new(MockBehavior.Strict);
        loader.Setup(s => s.LoadAsync(It.IsAny<CancellationToken>())).ReturnsAsync(baseline);
        PolicyPackContentDocument content = new()
        {
            ComplianceRuleKeys = ["all-providers", "azure-label", "aws-label", "shared-label"],
            Metadata = { [PolicyPackCuratedRulesMetadataKey.V1] = document.ToJsonString() },
        };
        Mock<IEffectiveGovernanceLoader> governance = new(MockBehavior.Strict);
        governance.Setup(g => g.LoadEffectiveContentAsync(
                scope.TenantId, scope.WorkspaceId, scope.ProjectId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(content);
        PolicyFilteredComplianceRulePackProvider provider = new(loader.Object, governance.Object, scopes.Object);

        Guid runGuid = Guid.NewGuid();
        string runId = runGuid.ToString("N");
        ArchitectureRequest request = new()
        {
            RequestId = "provider-review-fixture", SystemName = "Provider policy review",
            Description = "Review synthetic inventory labels.", CloudProvider = cloud,
            PolicyReferences = focusedPilot ? [FocusedPilotModePolicyPacks.ReferenceToken] : [],
        };
        RunGovernanceScopePinService pin = new();
        RunRecord header = new() { RunId = runGuid };
        pin.ApplyFocusedPilotFromRequest(header, request);
        Mock<IArchitectureRequestRepository> requests = new(MockBehavior.Strict);
        requests.Setup(r => r.GetByIdAsync(request.RequestId, It.IsAny<CancellationToken>())).ReturnsAsync(request);
        Mock<IRunRepository> runs = new(MockBehavior.Strict);
        runs.Setup(r => r.GetByIdAsync(scope, runGuid, It.IsAny<CancellationToken>())).ReturnsAsync(header);
        Mock<IRequestContentSafetyPrecheck> safety = new(MockBehavior.Strict);
        safety.Setup(s => s.EvaluateAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RequestContentSafetyResult { IsAllowed = true });
        InMemoryAgentTaskRepository tasks = new();
        await tasks.CreateManyAsync(
            [new AgentTask { TaskId = "provider-review-task", RunId = runId, AgentType = AgentType.Topology }],
            CancellationToken.None);

        Mock<IEvidenceBuilder> evidence = new(MockBehavior.Strict);
        evidence.Setup(e => e.BuildAsync(runId, request, It.IsAny<CancellationToken>()))
            .Returns(async (string _, ArchitectureRequest _, CancellationToken ct) =>
            {
                await AssertExpectedRulesAsync("preparation", ct);
                return new AgentEvidencePackage();
            });
        AgentLoopPrepareStage prepare = new(
            requests.Object, safety.Object, scopes.Object, runs.Object, pin, tasks, evidence.Object,
            new NoOpEvidencePackageInjectionMitigator(), new NoOpAgentEvidenceUntrustedInputSanitizer(),
            NullLogger<AgentLoopPrepareStage>.Instance);

        Mock<IAgentLoopInvokeStage> invoke = new(MockBehavior.Strict);
        invoke.Setup(s => s.InvokeAsync(It.IsAny<AgentLoopPreparedBatch>(), It.IsAny<CancellationToken>()))
            .Returns(async (AgentLoopPreparedBatch _, CancellationToken ct) =>
            {
                await AssertExpectedRulesAsync("invocation", ct);
                return Array.Empty<AgentResult>();
            });
        Mock<IAgentLoopPersistStage> persist = new(MockBehavior.Strict);
        persist.Setup(s => s.PersistAsync(
                It.IsAny<AgentLoopPreparedBatch>(), It.IsAny<IReadOnlyList<AgentResult>>(), It.IsAny<CancellationToken>()))
            .Returns(async (AgentLoopPreparedBatch _, IReadOnlyList<AgentResult> _, CancellationToken ct) =>
            {
                await AssertExpectedRulesAsync("persistence", ct);
                return new ExecuteRunResult { RunId = runId };
            });
        ArchitectureRunExecuteAgentLoopStage stage = new(prepare, invoke.Object, persist.Object);
        ExecuteRunResult result = await stage.ExecuteRunAgentBatchAsync(
            new ArchitectureRun { RunId = runId, RequestId = request.RequestId }, runId, "fixture",
            CancellationToken.None);

        Assert.Equal(runId, result.RunId);
        Assert.Equal(CloudProvider.None, PilotModeGovernanceScope.ActiveCloudProvider);
        Assert.False(PilotModeGovernanceScope.IsActive);
        governance.Verify(g => g.LoadEffectiveContentAsync(
            scope.TenantId, scope.WorkspaceId, scope.ProjectId, It.IsAny<CancellationToken>()), Times.Exactly(3));

        async Task AssertExpectedRulesAsync(string phase, CancellationToken ct)
        {
            await Task.Yield();
            string[] expected = providerRule is null ? ["all-providers"] : ["all-providers", providerRule, "shared-label"];
            ComplianceRulePack pack = await provider.GetRulePackAsync(ct);
            Assert.Equal(expected, pack.Rules.Select(r => r.RuleId));
            Assert.True(PilotModeGovernanceScope.ActiveCloudProvider == cloud, $"Provider was not preserved during {phase}.");
            Assert.True(PilotModeGovernanceScope.IsActive == focusedPilot, $"Pilot mode was not preserved during {phase}.");
        }
    }
}
