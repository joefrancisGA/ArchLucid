using ArchLucid.Contracts.Governance.PolicyPacks;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Governance;

[Trait("Category", "Unit")]
public sealed class PolicyPackSemVerVersionTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void TryParse_rejects_blank(string? raw)
    {
        PolicyPackSemVerVersion.TryParse(raw, out _).Should().BeFalse();
    }

    [Theory]
    [InlineData("1.0.0", "1.0.0")]
    [InlineData(" 1.0.0 ", "1.0.0")]
    [InlineData("\t1.0.0\t", "1.0.0")]
    [InlineData(" v1.0.0 ", "v1.0.0")]
    public void TryParse_normalizes_surrounding_whitespace(string raw, string expected)
    {
        PolicyPackSemVerVersion.TryParse(raw, out PolicyPackSemVerVersion parsed).Should().BeTrue();
        parsed.Value.Should().Be(expected);
    }

    [Theory]
    [InlineData("not-semver")]
    [InlineData("1.0")]
    public void TryParse_rejects_invalid_semver(string raw)
    {
        PolicyPackSemVerVersion.TryParse(raw, out _).Should().BeFalse();
    }

    [Theory]
    [InlineData(50, true)]
    [InlineData(51, false)]
    public void TryParse_enforces_persisted_version_width_after_trimming(int width, bool expected)
    {
        const string prefix = "1.0.0+";
        string label = prefix + new string('a', width - prefix.Length);

        PolicyPackSemVerVersion.TryParse($" {label} ", out PolicyPackSemVerVersion parsed)
            .Should().Be(expected);
        if (expected)
            parsed.Value.Should().Be(label);
    }

    [Fact]
    public void NormalizeLookupKey_trims_without_semver_validation()
    {
        PolicyPackSemVerVersion.NormalizeLookupKey(" 1.0.0 ").Should().Be("1.0.0");
    }
    [Fact]
    public void Default_value_can_be_used_in_a_hash_set()
    {
        HashSet<PolicyPackSemVerVersion> versions = [];
        versions.Add(default).Should().BeTrue();
        versions.Add(default).Should().BeFalse();
    }
}
