using System.Text.Json;

using ArchLucid.Contracts.Agents;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Decisioning.Findings;
using ArchLucid.Decisioning.Findings.Factories;
using ArchLucid.Decisioning.Merge;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Runs.Orchestration;

[Trait("Category", "Unit")]
public sealed class AgentArchitectureFindingEmissionGateTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_real_citation_cannot_promote_a_contradicted_storage_setting(bool directSubmission)
    {
        const string citation = "doc:inventory.json#L12";
        // The fixture's independently recorded setting disagrees with the agent's interpretation.
        Assert.Equal(AzureInventoryStorageSharedKeyAccessState.Enabled,
            AzureInventoryStorageSharedKeyAccessResolver.Resolve(new Dictionary<string, string>
            {
                [AzureInventoryStorageSharedKeyAccessResolver.AllowSharedKeyAccessPropertyKey] = "true",
            }));
        ArchitectureFinding contradicted = new()
        {
            Message = "properties.allowSharedKeyAccess = false",
            EvidenceRefs = [citation],
            Classification = FindingClassification.DecisionGradeFinding,
        };
        ArchitectureFinding unrelated = new()
        {
            Message = "The documented storage account is missing an owner tag.",
            EvidenceRefs = [citation],
            Classification = FindingClassification.DecisionGradeFinding,
        };
        AgentResult result = new() { ResultId = "synthetic-storage", Findings = [contradicted, unrelated] };
        Assert.True(AgentArchitectureFindingProvenanceValidator.HasKindBProvenance(contradicted));
        Assert.False(AgentArchitectureFindingEmissionGate.HasTypedEmission(contradicted));

        Finding legacy = FindingFactory.CreateFromAgentArchitectureFinding(contradicted, result);
        Assert.Contains(citation, legacy.Trace.Citations);
        Assert.Equal(FindingClassification.ChecklistCoverage, legacy.Classification);
        Assert.EndsWith("lacks a scoped independent inventory receipt.",
            DecisionGradeFindingProvenanceValidator.GetViolation(legacy));

        if (directSubmission)
            AgentArchitectureFindingEmissionGate.HoldUnverifiedInventoryAssertions(result);
        else
            AgentArchitectureFindingEmissionGate.ApplyToResults([result]);

        Assert.Same(unrelated, Assert.Single(result.Findings));
        Assert.Equal(WithheldFindingReasons.ProvenanceHoldEmission, Assert.Single(result.WithheldFindings).Reason);
    }

    [Fact]
    public void HasTypedEmission_allows_checklist_coverage_without_evidence_refs()
    {
        ArchitectureFinding finding = new()
        {
            Classification = FindingClassification.ChecklistCoverage,
            Message = "Tagging hygiene gap",
        };

        AgentArchitectureFindingEmissionGate.HasTypedEmission(finding).Should().BeTrue();
    }

    [Fact]
    public void HasTypedEmission_rejects_prose_only_decision_grade_finding()
    {
        ArchitectureFinding finding = new()
        {
            Classification = FindingClassification.DecisionGradeFinding,
            Message = "Unreferenced compliance concern",
        };

        AgentArchitectureFindingEmissionGate.HasTypedEmission(finding).Should().BeFalse();
    }

    [Theory]
    [InlineData("evidence:control-1")]
    [InlineData("doc:manifest.json#services")]
    public void HasTypedEmission_rejects_non_resolvable_evidence_refs(string reference)
    {
        ArchitectureFinding finding = new()
        {
            Classification = FindingClassification.DecisionGradeFinding,
            Message = "Opaque evidence ref",
            EvidenceRefs = [reference],
        };

        AgentArchitectureFindingEmissionGate.HasTypedEmission(finding).Should().BeFalse();
    }

    [Fact]
    public void HasTypedEmission_allows_resolvable_doc_ref()
    {
        ArchitectureFinding finding = new()
        {
            Classification = FindingClassification.DecisionGradeFinding,
            Message = "Cited concern",
            EvidenceRefs = ["doc:manifest.json#L12"],
        };

        AgentArchitectureFindingEmissionGate.HasTypedEmission(finding).Should().BeTrue();
    }

    [Fact]
    public void ApplyToResults_strips_prose_only_findings()
    {
        AgentResult result = new()
        {
            AgentType = AgentType.Compliance,
            Findings =
            [
                new ArchitectureFinding
                {
                    Classification = FindingClassification.DecisionGradeFinding,
                    Message = "Prose only",
                },
                new ArchitectureFinding
                {
                    Classification = FindingClassification.DecisionGradeFinding,
                    Message = "Typed",
                    EvidenceRefs = ["doc:manifest.json#L12"],
                },
            ],
        };

        AgentArchitectureFindingEmissionGate.ApplyToResults([result]);

        result.Findings.Should().ContainSingle();
        result.Findings[0].Message.Should().Be("Typed");
        result.WithheldFindings.Should().ContainSingle();
        result.WithheldFindings[0].Reason.Should().Be(WithheldFindingReasons.ProseOnlyEmission);
    }

    [Fact]
    public void ApplyToResults_holds_non_resolvable_refs_in_provenance_withheld_band()
    {
        AgentResult result = new()
        {
            AgentType = AgentType.Compliance,
            Findings =
            [
                new ArchitectureFinding
                {
                    Classification = FindingClassification.DecisionGradeFinding,
                    Message = "Opaque evidence ref",
                    EvidenceRefs = ["evidence:control-1"],
                },
            ],
        };

        AgentArchitectureFindingEmissionGate.ApplyToResults([result]);

        result.Findings.Should().BeEmpty();
        result.WithheldFindings.Should().ContainSingle();
        result.WithheldFindings[0].Reason.Should().Be(WithheldFindingReasons.ProvenanceHoldEmission);
    }

    [Fact]
    public void ApplyToResults_skips_null_finding_entries()
    {
        AgentResult result = new()
        {
            AgentType = AgentType.Compliance,
            Findings =
            [
                null!,
                new ArchitectureFinding
                {
                    Classification = FindingClassification.DecisionGradeFinding,
                    Message = "Prose only",
                },
            ],
        };

        AgentArchitectureFindingEmissionGate.ApplyToResults([result]);

        result.Findings.Should().BeEmpty();
        result.WithheldFindings.Should().ContainSingle();
        result.WithheldFindings[0].Reason.Should().Be(WithheldFindingReasons.ProseOnlyEmission);
    }

    [Fact]
    public void ApplyToResults_tolerates_null_withheld_findings_on_deserialized_result()
    {
        const string json =
            """
            {
              "taskId": "task-1",
              "runId": "run-1",
              "agentType": "Compliance",
              "findings": [
                {
                  "classification": "DecisionGradeFinding",
                  "message": "Prose only"
                }
              ],
              "withheldFindings": null
            }
            """;

        AgentResult? result = JsonSerializer.Deserialize<AgentResult>(json, ContractJson.Default);
        result.Should().NotBeNull();

        AgentArchitectureFindingEmissionGate.ApplyToResults([result!]);

        result!.Findings.Should().BeEmpty();
        result.WithheldFindings.Should().ContainSingle();
        result.WithheldFindings[0].Reason.Should().Be(WithheldFindingReasons.ProseOnlyEmission);
    }
}
