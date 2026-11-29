using ArchLucid.Application.InfraEvidence.OperationalSecurityFindings;

using FluentAssertions;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class AdvisoryAliasInputParseTests
{
    [Theory]
    [InlineData(" cVe-2026-12345 ", "CVE-2026-12345")]
    [InlineData("CVE-1999-0001", "CVE-1999-0001")]
    public void Parse_normalizes_cve_ids(string raw, string expected)
    {
        string json = $$"""
            {
              "cveId": "{{raw}}",
              "targetKey": "runtime/app",
              "revision": "rev-1",
              "defenderRecommendationId": "defender-recommendation",
              "crosswalkVersion": "2026.1"
            }
            """;

        AdvisoryAliasInput? parsed = AdvisoryAliasInput.Parse(json);

        parsed.Should().NotBeNull();
        parsed!.CveId.Should().Be(expected);
        parsed.TargetKey.Should().Be("RUNTIME/APP");
    }

    [Theory]
    [InlineData("")]
    [InlineData("CVE-26-1")]
    [InlineData("CVE-2026-ABC")]
    public void Parse_rejects_invalid_cve_ids(string raw)
    {
        string json = $$"""
            {
              "cveId": "{{raw}}",
              "targetKey": "runtime/app",
              "revision": "rev-1",
              "defenderRecommendationId": "defender-recommendation",
              "crosswalkVersion": "2026.1"
            }
            """;

        AdvisoryAliasInput.Parse(json).Should().BeNull();
    }

    [Fact]
    public void FindingKey_separates_revision_scope_by_target_key_and_deployment()
    {
        AdvisoryAliasInput? alias = AdvisoryAliasInput.Parse("""
            {
              "cveId": "CVE-2026-12345",
              "targetKey": "runtime/app",
              "revision": "rev-1",
              "defenderRecommendationId": "defender-recommendation",
              "crosswalkVersion": "2026.1"
            }
            """);

        Guid resource = Guid.Parse("11111111-1111-1111-1111-111111111111");

        alias.Should().NotBeNull();
        alias!.FindingKey(resource).Should().Be($"CVE-2026-12345:{resource:N}:RUNTIME/APP");
        alias.FindingKey(null).Should().Be("CVE-2026-12345:platform:RUNTIME/APP");
    }
}
