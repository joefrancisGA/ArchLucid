using System.Text.Json;

using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Findings;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Architecture;

[Trait("Category", "Unit")]
public sealed class ArchitectureQuickScanResponseDeserializationTests
{
    [Fact]
    public void Deserialize_null_list_properties_yields_empty_lists_not_null()
    {
        const string json = """
            {
              "scanId": "scan-1",
              "systemName": "Demo",
              "primaryEnvironment": "prod",
              "summary": "ok",
              "findings": null,
              "positiveObservations": null,
              "recommendedNextSteps": null,
              "completedUtc": "2026-10-15T00:00:00Z",
              "demonstrationDisclaimer": "sample"
            }
            """;

        ArchitectureQuickScanResponse response =
            JsonSerializer.Deserialize<ArchitectureQuickScanResponse>(json, ContractJson.CamelCaseCompact)!;

        response.Findings.Should().NotBeNull().And.BeEmpty();
        response.PositiveObservations.Should().NotBeNull().And.BeEmpty();
        response.RecommendedNextSteps.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_sample_preserves_guidance_and_disclaimer()
    {
        const string json = """
            {
              "scanId": "scan-demo-1",
              "systemName": "Demo",
              "primaryEnvironment": "Azure",
              "summary": "Demonstration review",
              "findings": [{
                "title": "Restore verification",
                "description": "The sample does not show restore verification.",
                "severity": "Warning"
              }],
              "positiveObservations": ["Backup schedule documented"],
              "recommendedNextSteps": ["Verify a backup restore"],
              "completedUtc": "2026-10-15T00:00:00Z",
              "isSampleResult": true,
              "demonstrationDisclaimer": "Sample result"
            }
            """;

        ArchitectureQuickScanResponse response =
            JsonSerializer.Deserialize<ArchitectureQuickScanResponse>(json, ContractJson.CamelCaseCompact)!;

        response.IsSampleResult.Should().BeTrue();
        response.DemonstrationDisclaimer.Should().Be("Sample result");
        response.Findings.Should().ContainSingle().Which.Severity.Should().Be(FindingSeverity.Warning);
        response.PositiveObservations.Should().Equal("Backup schedule documented");
        response.RecommendedNextSteps.Should().Equal("Verify a backup restore");
    }
}
