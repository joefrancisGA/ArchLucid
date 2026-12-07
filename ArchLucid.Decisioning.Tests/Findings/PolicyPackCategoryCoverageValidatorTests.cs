using ArchLucid.Contracts.Architecture;
using ArchLucid.Decisioning.Findings;
using ArchLucid.Decisioning.Models;

using FluentAssertions;

namespace ArchLucid.Decisioning.Tests.Findings;

[Trait("Category", "Unit")]
public sealed class PolicyPackCategoryCoverageValidatorTests
{
    [Fact]
    public void GetMissingCategoryViolations_treats_successful_security_engine_type_as_security_coverage()
    {
        FindingAnalysisContext context = new()
        {
            EnabledPolicyPackIds = ["tenant-security-pack"],
            RequiredFindingCategories = ["Security"],
        };

        IReadOnlyList<string> violations = PolicyPackCategoryCoverageValidator.GetMissingCategoryViolations(
            context,
            findings: [],
            successfulEngineTypes: new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "security-coverage" });

        violations.Should().BeEmpty();
    }

    [Fact]
    public void GetMissingCategoryViolations_treats_successful_topology_engine_type_as_topology_coverage()
    {
        FindingAnalysisContext context = new()
        {
            EnabledPolicyPackIds = ["tenant-topology-pack"],
            RequiredFindingCategories = ["Topology"],
        };

        IReadOnlyList<string> violations = PolicyPackCategoryCoverageValidator.GetMissingCategoryViolations(
            context,
            findings: [],
            successfulEngineTypes: new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "topology-structure" });

        violations.Should().BeEmpty();
    }

    [Fact]
    public void GetMissingCategoryViolations_derives_requirement_from_pack_when_required_categories_empty()
    {
        FindingAnalysisContext context = new()
        {
            EnabledPolicyPackIds = ["tenant-requirement-pack"],
            RequiredFindingCategories = [],
        };

        IReadOnlyList<string> violations = PolicyPackCategoryCoverageValidator.GetMissingCategoryViolations(
            context,
            findings: [],
            successfulEngineTypes: new HashSet<string>(StringComparer.OrdinalIgnoreCase));

        violations.Should().ContainSingle(v => v.Contains("Requirement"));
    }

    [Fact]
    public void GetMissingCategoryViolations_derives_policy_from_compliance_pack_when_required_categories_empty()
    {
        FindingAnalysisContext context = new()
        {
            EnabledPolicyPackIds = ["tenant-compliance-pack"],
            RequiredFindingCategories = [],
        };

        IReadOnlyList<string> violations = PolicyPackCategoryCoverageValidator.GetMissingCategoryViolations(
            context,
            findings: [],
            successfulEngineTypes: new HashSet<string>(StringComparer.OrdinalIgnoreCase));

        violations.Should().ContainSingle(v => v.Contains("Policy"));
    }
}
