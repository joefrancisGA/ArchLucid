using ArchLucid.Application.Roi;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Roi;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Roi;

[Trait("Suite", "Core")]
public sealed class SponsorBusinessImpactCategoryClassifierTests
{
    [Fact]
    public void Build_buckets_security_compliance_and_reliability_themes()
    {
        List<ArchitectureFinding> findings =
        [
            Finding("Security hardening"),
            Finding("Compliance gap"),
            Finding("Privacy control"),
            Finding("Reliability risk"),
            Finding("Availability concern"),
            Finding("Cost optimization"),
        ];

        SponsorBusinessImpactCategoryCounts counts =
            SponsorBusinessImpactCategoryClassifier.Build(findings);

        counts.SecurityThemeCount.Should().Be(1);
        counts.ComplianceThemeCount.Should().Be(2);
        counts.SecurityComplianceThemeCount.Should().Be(3);
        counts.ReliabilityThemeCount.Should().Be(2);
        counts.CostThemeCount.Should().Be(1);
        counts.GovernanceThemeCount.Should().Be(0);
        counts.OtherThemeCount.Should().Be(0);
    }

    [Fact]
    public void Build_maps_unmatched_categories_to_other()
    {
        SponsorBusinessImpactCategoryCounts counts =
            SponsorBusinessImpactCategoryClassifier.Build([Finding("Cost optimization")]);

        counts.CostThemeCount.Should().Be(1);
        counts.OtherThemeCount.Should().Be(0);
        counts.SecurityComplianceThemeCount.Should().Be(0);
        counts.ReliabilityThemeCount.Should().Be(0);
    }

    [Fact]
    public void Build_maps_governance_category()
    {
        SponsorBusinessImpactCategoryCounts counts =
            SponsorBusinessImpactCategoryClassifier.Build([Finding("Governance drift")]);

        counts.GovernanceThemeCount.Should().Be(1);
        counts.OtherThemeCount.Should().Be(0);
    }

    [Fact]
    public void Build_counts_an_unmatched_category_in_other_without_reclassifying_cost()
    {
        SponsorBusinessImpactCategoryCounts counts =
            SponsorBusinessImpactCategoryClassifier.Build(
                [Finding("Documentation clarity"), Finding("Cost optimization")]);

        counts.OtherThemeCount.Should().Be(1);
        counts.CostThemeCount.Should().Be(1);
        counts.SecurityComplianceThemeCount.Should().Be(0);
        counts.ReliabilityThemeCount.Should().Be(0);
        counts.GovernanceThemeCount.Should().Be(0);
    }

    private static ArchitectureFinding Finding(string category) => new()
    {
        FindingId = Guid.NewGuid().ToString("N"),
        Category = category,
        Message = "sample",
        Severity = FindingSeverity.Warning,
        SourceAgent = AgentType.Topology,
    };
}
