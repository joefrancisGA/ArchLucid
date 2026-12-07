using ArchLucid.Application.Analysis;
using ArchLucid.Contracts.ArchitectureIntelligence;
using ArchLucid.Contracts.Findings;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Analysis;

[Trait("Category", "Unit")]
public sealed class CompareQualityDeltaCalculatorTests
{
    [Fact]
    public void Build_counts_high_severity_findings_from_run_findings()
    {
        ArchitectureKnowledgeModel empty = new()
        {
            ModelId = "m1",
            TenantId = "tenant",
            RunId = "run-left",
        };

        List<ArchitectureFinding> leftFindings = [
            new() { FindingId = "f1", Severity = FindingSeverity.Critical, Message = "critical gap" },
            new() { FindingId = "f2", Severity = FindingSeverity.Warning, Message = "warning only" },
        ];

        List<ArchitectureFinding> rightFindings = [
            new() { FindingId = "f3", Severity = FindingSeverity.Error, Message = "high gap" },
        ];

        CompareQualityDeltaCounts counts = CompareQualityDeltaCalculator.Build(
            empty,
            leftFindings,
            empty,
            rightFindings)!;

        counts.HighSeverityBefore.Should().Be(1);
        counts.HighSeverityAfter.Should().Be(1);
        counts.UnsupportedAssumptionsBefore.Should().Be(0);
        counts.UnsupportedAssumptionsAfter.Should().Be(0);
    }

    [Fact]
    public void Build_ignores_muted_findings_for_high_severity()
    {
        ArchitectureKnowledgeModel empty = new()
        {
            ModelId = "m1",
            TenantId = "tenant",
            RunId = "run-left",
        };

        List<ArchitectureFinding> findings = [
            new()
            {
                FindingId = "f1",
                Severity = FindingSeverity.Critical,
                Message = "muted critical",
                IsMuted = true,
            },
        ];

        CompareQualityDeltaCounts counts = CompareQualityDeltaCalculator.Build(empty, findings, empty, findings)!;

        counts.HighSeverityBefore.Should().Be(0);
        counts.HighSeverityAfter.Should().Be(0);
    }

    [Fact]
    public void Build_returns_null_when_after_model_is_missing_instead_of_fabricating_improvement()
    {
        ArchitectureKnowledgeModel left = new()
        {
            ModelId = "m1",
            TenantId = "tenant",
            RunId = "run-left",
            Elements =
            [
                new()
                {
                    ElementId = "req-1",
                    Kind = ArchitectureElementKind.FunctionalRequirement,
                    Name = "Req 1",
                },
                new()
                {
                    ElementId = "req-2",
                    Kind = ArchitectureElementKind.FunctionalRequirement,
                    Name = "Req 2",
                },
                new()
                {
                    ElementId = "req-3",
                    Kind = ArchitectureElementKind.FunctionalRequirement,
                    Name = "Req 3",
                },
            ],
        };

        CompareQualityDeltaCounts? counts = CompareQualityDeltaCalculator.Build(left, [], null, []);

        counts.Should().BeNull();
    }

    [Fact]
    public void Build_returns_null_when_before_model_is_missing()
    {
        ArchitectureKnowledgeModel right = new()
        {
            ModelId = "m2",
            TenantId = "tenant",
            RunId = "run-right",
        };

        CompareQualityDeltaCounts? counts = CompareQualityDeltaCalculator.Build(null, [], right, []);

        counts.Should().BeNull();
    }

    [Fact]
    public void Build_high_severity_delta_uses_severity_only_not_finding_taxonomy_dimension()
    {
        ArchitectureKnowledgeModel empty = new()
        {
            ModelId = "m1",
            TenantId = "tenant",
            RunId = "run-left",
        };

        ArchitectureFinding costStyledFinding = new()
        {
            FindingId = "f-cost",
            Severity = FindingSeverity.Error,
            Message = "cost ceiling",
            Category = "cost",
        };

        CompareQualityDeltaCounts counts = CompareQualityDeltaCalculator.Build(
            empty,
            [],
            empty,
            [costStyledFinding])!;

        counts.HighSeverityAfter.Should().Be(1);
    }

    [Fact]
    public void Build_counts_uncovered_requirements_on_each_side_independently()
    {
        ArchitectureKnowledgeModel before = new()
        {
            ModelId = "before",
            TenantId = "tenant",
            RunId = "run-before",
            Elements =
            [
                new() { ElementId = "req-a", Name = "Requirement A", Kind = ArchitectureElementKind.FunctionalRequirement },
                new() { ElementId = "req-b", Name = "Requirement B", Kind = ArchitectureElementKind.FunctionalRequirement },
                new() { ElementId = "component-a", Name = "Component A", Kind = ArchitectureElementKind.Component },
            ],
        };
        ArchitectureKnowledgeModel after = new()
        {
            ModelId = "after",
            TenantId = "tenant",
            RunId = "run-after",
            Elements =
            [
                new() { ElementId = "req-a", Name = "Requirement A", Kind = ArchitectureElementKind.FunctionalRequirement },
                new() { ElementId = "component-a", Name = "Component A", Kind = ArchitectureElementKind.Component },
                new() { ElementId = "component-b", Name = "Component B", Kind = ArchitectureElementKind.Component },
            ],
        };

        CompareQualityDeltaCounts counts = CompareQualityDeltaCalculator.Build(before, [], after, [])!;

        counts.UncoveredMandatoryBefore.Should().Be(1);
        counts.UncoveredMandatoryAfter.Should().Be(0);
    }
}
