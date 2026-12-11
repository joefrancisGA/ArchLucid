using ArchLucid.Application.Governance.Preview;
using ArchLucid.Contracts.Governance.Preview;
using ArchLucid.Contracts.Manifest;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class GovernanceManifestComparerTests
{
    [Theory]
    [InlineData("ComplianceTags")]
    [InlineData("PolicyConstraints")]
    [InlineData("RequiredControls")]
    public void Compare_distinguishes_one_entry_containing_a_comma_from_two_entries(string key)
    {
        ManifestGovernance current = WithEntries(key, ["alpha, beta"]);
        ManifestGovernance candidate = WithEntries(key, ["beta", "alpha"]);

        GovernanceDiffItem difference = Assert.Single(GovernanceManifestComparer.Compare(current, candidate));

        Assert.Equal(key, difference.Key);
        Assert.Equal(GovernanceDiffChangeType.Changed, difference.ChangeType);
        Assert.Equal("""["alpha, beta"]""", difference.CurrentValue);
        Assert.Equal("""["alpha","beta"]""", difference.PreviewValue);
        Assert.NotEqual(difference.CurrentValue, difference.PreviewValue);
    }

    [Fact]
    public void Compare_does_not_flag_reordered_case_variant_entries()
    {
        ManifestGovernance current = new() { RequiredControls = ["beta", "BETA"] };
        ManifestGovernance candidate = new() { RequiredControls = ["BETA", "beta"] };

        Assert.Empty(GovernanceManifestComparer.Compare(current, candidate));
    }

    [Fact]
    public void Compare_keeps_the_usual_display_for_unambiguous_entries()
    {
        ManifestGovernance current = new() { RequiredControls = [" ", " beta "] };
        ManifestGovernance candidate = new() { RequiredControls = ["beta", "alpha"] };

        GovernanceDiffItem difference = Assert.Single(GovernanceManifestComparer.Compare(current, candidate));

        Assert.Equal("beta", difference.CurrentValue);
        Assert.Equal("alpha, beta", difference.PreviewValue);
    }

    private static ManifestGovernance WithEntries(string key, List<string> entries) => key switch
    {
        "ComplianceTags" => new ManifestGovernance { ComplianceTags = entries },
        "PolicyConstraints" => new ManifestGovernance { PolicyConstraints = entries },
        _ => new ManifestGovernance { RequiredControls = entries },
    };
}
