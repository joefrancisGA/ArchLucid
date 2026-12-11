using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Persistence.Graph;
using ArchLucid.Core.Findings;
using ArchLucid.Decisioning.Findings;
using ArchLucid.Decisioning.Interfaces;
using ArchLucid.Decisioning.Services;
using ArchLucid.KnowledgeGraph;
using ArchLucid.KnowledgeGraph.Diagram;
using ArchLucid.KnowledgeGraph.Models;

using FluentAssertions;

using Moq;

namespace ArchLucid.Decisioning.Tests.Findings;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class FindingProvenanceValidatorTests
{
    private readonly FindingProvenanceValidator _sut = new();

    [Fact]
    public void GetEmissionViolation_exempts_checklist_coverage()
    {
        Finding finding = new()
        {
            FindingId = "check-1",
            FindingType = "TopologyGap",
            Category = "Topology",
            Classification = FindingClassification.ChecklistCoverage,
        };

        _sut.GetEmissionViolation(finding).Should().BeNull();
    }

    [Fact]
    public void GetEmissionViolation_exempts_agent_architecture_findings()
    {
        Finding finding = new()
        {
            FindingId = "agent-1",
            FindingType = "AgentArchitectureFinding-Compliance",
            Category = "Compliance",
            Trace = new ExplainabilityTrace(),
        };

        _sut.GetEmissionViolation(finding).Should().BeNull();
    }

    [Fact]
    public void GetEmissionViolation_exempts_merge_conflict_triage_rows()
    {
        Finding finding = new()
        {
            FindingId = "conflict-1",
            FindingType = FindingMergeConflictPresenter.FindingType,
            Category = "Security",
            EngineType = FindingSnapshotConfluentMerger.ConflictEngineType,
            RelatedNodeIds = [],
            Trace = new ExplainabilityTrace { RulesApplied = [FindingMergeConflictPresenter.PolicyRuleId] },
        };

        _sut.GetEmissionViolation(finding).Should().BeNull();
    }

    [Fact]
    public void GetEmissionViolation_requires_typed_engine_nodes_and_rules()
    {
        Finding finding = new()
        {
            FindingId = "engine-1",
            FindingType = "TopologyGap",
            Category = "Topology",
            EngineType = "topology-gap",
        };

        _sut.GetEmissionViolation(finding)
            .Should()
            .Be("Finding 'engine-1' (TopologyGap) lacks typed-engine Evidence provenance.");
    }

    [Fact]
    public void GetEmissionViolation_allows_typed_engine_with_nodes_and_rules()
    {
        Finding finding = new()
        {
            FindingId = "engine-1",
            FindingType = "TopologyGap",
            Category = "Topology",
            EngineType = "topology-gap",
            RelatedNodeIds = ["node-1"],
            Trace = new ExplainabilityTrace { RulesApplied = ["topology-gap-rule"] },
        };

        _sut.GetEmissionViolation(finding).Should().BeNull();
    }
}

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class FindingProvenanceEmissionApplicatorTests
{
    [Fact]
    public void Apply_holds_typed_finding_without_kind_a_in_checklist_band()
    {
        Finding finding = new()
        {
            FindingId = "engine-1",
            FindingType = "TopologyGap",
            Category = "Topology",
            EngineType = "topology-gap",
            Classification = FindingClassification.DecisionGradeFinding,
            Treatment = FindingTreatment.Promote,
        };

        Mock<IFindingProvenanceValidator> validator = new(MockBehavior.Strict);
        validator
            .Setup(v => v.GetEmissionViolation(finding))
            .Returns("Finding 'engine-1' (TopologyGap) lacks typed-engine provenance.");

        FindingProvenanceEmissionApplicator.Apply([finding], validator.Object);

        finding.Classification.Should().Be(FindingClassification.ChecklistCoverage);
        finding.Treatment.Should().Be(FindingTreatment.DemoteToChecklist);
        finding.Trace!.Notes.Should().ContainSingle(note => note.StartsWith("provenance-hold:", StringComparison.Ordinal));
    }

    [Fact]
    public void Apply_leaves_provenance_complete_finding_unchanged()
    {
        Finding finding = new()
        {
            FindingId = "engine-1",
            FindingType = "TopologyGap",
            Category = "Topology",
            EngineType = "topology-gap",
            Classification = FindingClassification.DecisionGradeFinding,
            Treatment = FindingTreatment.Promote,
            RelatedNodeIds = ["node-1"],
            Trace = new ExplainabilityTrace { RulesApplied = ["topology-gap-rule"] },
        };

        Mock<IFindingProvenanceValidator> validator = new(MockBehavior.Strict);
        validator.Setup(v => v.GetEmissionViolation(finding)).Returns((string?)null);

        FindingProvenanceEmissionApplicator.Apply([finding], validator.Object);

        finding.Classification.Should().Be(FindingClassification.DecisionGradeFinding);
        finding.Treatment.Should().Be(FindingTreatment.Promote);
    }

    [Fact]
    public void Apply_records_hold_note_when_density_already_demoted_missing_kind_a()
    {
        Finding finding = new()
        {
            FindingId = "engine-1",
            FindingType = "TopologyGap",
            Category = "Topology",
            EngineType = "topology-gap",
            Classification = FindingClassification.ChecklistCoverage,
            Treatment = FindingTreatment.DemoteToChecklist,
            InsightDensityScore = 40,
            Trace = new ExplainabilityTrace
            {
                Notes = ["evidence:doc:manifest.json#services"],
            },
        };

        FindingProvenanceEmissionApplicator.Apply([finding], new FindingProvenanceValidator());

        finding.Classification.Should().Be(FindingClassification.ChecklistCoverage);
        finding.Treatment.Should().Be(FindingTreatment.DemoteToChecklist);
        finding.InsightDensityScore.Should().Be(40);
        finding.Trace!.Notes.Should().Contain(note => note.StartsWith("provenance-hold:", StringComparison.Ordinal));
    }

    [Fact]
    public void EnrichDiagramEvidenceRefs_appends_diagram_ref_for_typed_engine_finding_on_mermaid_node()
    {
        const string evidenceItemId = "evidence-mermaid-1";
        const string shapeId = "checkout-api";

        GraphSnapshot graphSnapshot = new()
        {
            GraphSnapshotId = Guid.NewGuid(),
            Nodes =
            [
                new GraphNode
                {
                    NodeId = $"diagram-node:{shapeId}",
                    NodeType = GraphNodeTypes.TopologyResource,
                    Label = shapeId,
                    SourceType = StructuredDiagramGraphSourceTypes.StructuredDiagram,
                    SourceId = shapeId,
                    Properties = new Dictionary<string, string>(StringComparer.Ordinal)
                    {
                        [StructuredDiagramGraphPropertyKeys.SourceEvidenceItemId] = evidenceItemId,
                    },
                },
            ],
        };

        Finding finding = new()
        {
            FindingId = "engine-diagram-1",
            FindingType = "TopologyGap",
            Category = "Topology",
            EngineType = "topology-gap",
            RelatedNodeIds = [$"diagram-node:{shapeId}"],
            EvidenceRefs = [],
            Trace = new ExplainabilityTrace { RulesApplied = ["topology-gap-rule"] },
        };

        FindingProvenanceEmissionApplicator.EnrichDiagramEvidenceRefs([finding], graphSnapshot);

        finding.EvidenceRefs.Should().ContainSingle()
            .Which.Should().Be(DiagramEvidenceCitationRefs.Format(evidenceItemId, shapeId));
        DiagramPackageCitationIndex packageIndex = DiagramPackageCitationIndex.FromModels(
            [
                new ArchitectureDiagramModelRecord
                {
                    SourceEvidenceItemId = evidenceItemId,
                    ExtractionMethod = DiagramExtractionMethods.StructuredParse,
                    Nodes =
                    [
                        new ArchitectureDiagramNodeRecord
                        {
                            Id = shapeId,
                            Label = shapeId,
                        },
                    ],
                },
            ]);

        GenericArchitectureAdvicePatterns.HasConcreteEvidenceCitation(finding.EvidenceRefs, packageIndex)
            .Should().BeTrue();
    }
}
