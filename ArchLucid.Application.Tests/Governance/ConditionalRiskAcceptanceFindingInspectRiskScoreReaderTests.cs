using System.Text.Json;

using ArchLucid.Application.Governance;
using ArchLucid.Contracts.Findings;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class ConditionalRiskAcceptanceFindingInspectRiskScoreReaderTests
{
    [Fact]
    public void Prefers_typed_payload_riskScore_over_severity_mapping()
    {
        JsonElement payload = JsonDocument.Parse("""{"riskScore":16}""").RootElement;

        FindingInspectResponse inspect = new()
        {
            Severity = FindingSeverity.Warning,
            SeverityStored = true,
            TypedPayload = payload,
        };

        ConditionalRiskAcceptanceFindingInspectRiskScoreReader.TryRead(inspect).Should().Be(16);
    }

    [Fact]
    public void Falls_back_to_severity_when_payload_has_no_numeric_risk()
    {
        FindingInspectResponse inspect = new()
        {
            Severity = FindingSeverity.Critical,
            SeverityStored = true,
        };

        ConditionalRiskAcceptanceFindingInspectRiskScoreReader.TryRead(inspect).Should().Be(30);
    }
}