using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Findings;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Findings;

[Trait("Category", "Unit")]
public sealed class ArchitectureFindingJsonConverterTests
{
    [Fact]
    public void Deserialize_prefers_canonical_message_over_conflicting_legacy_aliases()
    {
        const string json = """
            {
              "description": "Legacy description",
              "title": "Legacy title",
              "message": "  Restore verification is missing from the evidence.  ",
              "recommendation": "Verify a restore"
            }
            """;

        ArchitectureFinding finding = JsonSerializer.Deserialize<ArchitectureFinding>(json, CreateOptions())!;

        finding.Message.Should().Be("Restore verification is missing from the evidence.");
    }

    [Theory]
    [InlineData("""{"severityStored":true,"sourceAgentStored":true,"enforcementTierStored":true}""")]
    [InlineData("""{"severity":" ","severityStored":true,"sourceAgent":"0","sourceAgentStored":true,"enforcementTierStored":true}""")]
    public void Deserialize_stored_flags_cannot_fabricate_missing_enum_evidence(string json)
    {
        ArchitectureFinding finding = JsonSerializer.Deserialize<ArchitectureFinding>(json, CreateOptions())!;
        finding.SeverityStored.Should().BeFalse();
        finding.SourceAgentStored.Should().BeFalse();
        finding.EnforcementTierStored.Should().BeFalse();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Deserialize_explicit_enum_values_honor_stored_flags(bool stored)
    {
        string json = "{\"severity\":\"Critical\",\"sourceAgent\":\"Compliance\",\"enforcementTier\":\"Advisory\","
            + "\"severityStored\":" + JsonSerializer.Serialize(stored)
            + ",\"sourceAgentStored\":" + JsonSerializer.Serialize(stored)
            + ",\"enforcementTierStored\":" + JsonSerializer.Serialize(stored) + "}";
        ArchitectureFinding finding = JsonSerializer.Deserialize<ArchitectureFinding>(json, CreateOptions())!;
        finding.SeverityStored.Should().Be(stored);
        finding.SourceAgentStored.Should().Be(stored);
        finding.EnforcementTierStored.Should().Be(stored);
        finding.Severity.Should().Be(FindingSeverity.Critical);
        finding.SourceAgent.Should().Be(AgentType.Compliance);
        finding.EnforcementTier.Should().Be(FindingEnforcementTier.Advisory);
    }

    [Fact]
    public void Deserialize_mapsDescriptionAndLegacyHighSeverity()
    {
        const string json = """
                            {
                              "severity": "High",
                              "category": "Compliance",
                              "enforcementTier": "PolicyViolation",
                              "description": "Private endpoints required."
                            }
                            """;

        JsonSerializerOptions options = CreateOptions();

        ArchitectureFinding? finding = JsonSerializer.Deserialize<ArchitectureFinding>(json, options);

        finding.Should().NotBeNull();
        finding!.Severity.Should().Be(FindingSeverity.Error);
        finding.Message.Should().Be("Private endpoints required.");
    }

    [Fact]
    public void Deserialize_withoutInsightDensityFields_leavesThemNull()
    {
        const string json = """
                            {
                              "severity": "Warning",
                              "category": "Topology",
                              "enforcementTier": "PolicyViolation",
                              "message": "Missing subnet for worker pool."
                            }
                            """;

        JsonSerializerOptions options = CreateOptions();

        ArchitectureFinding? finding = JsonSerializer.Deserialize<ArchitectureFinding>(json, options);

        finding.Should().NotBeNull();
        finding!.InsightDensityScore.Should().BeNull();
        finding.Treatment.Should().BeNull();
        finding.Classification.Should().BeNull();
        finding.WhyThisIsNotGeneric.Should().BeNull();
        finding.PrincipalArchitectValue.Should().BeNull();
        finding.DecisionConsequence.Should().BeNull();
    }

    [Theory]
    [InlineData("whyThisIsNotGeneric", "42")]
    [InlineData("principalArchitectValue", "true")]
    [InlineData("decisionConsequence", """{"note":"not a string"}""")]
    [InlineData("whyThisIsNotGeneric", """["not a string"]""")]
    public void Deserialize_non_text_optional_commentary_does_not_discard_findings(
        string propertyName, string token)
    {
        string json = $$"""
                        [
                          {
                            "severity": "Warning",
                            "sourceAgent": "Topology",
                            "enforcementTier": "Advisory",
                            "message": "Check the worker topology",
                            "evidenceRefs": ["doc:topology.md#L12"],
                            "{{propertyName}}": {{token}}
                          },
                          {
                            "severity": "Info",
                            "message": "Keep the other finding",
                            "whyThisIsNotGeneric": "Observed worker topology"
                          }
                        ]
                        """;

        ArchitectureFinding[] findings = JsonSerializer.Deserialize<ArchitectureFinding[]>(json, CreateOptions())!;

        findings.Should().HaveCount(2);
        findings[0].Message.Should().Be("Check the worker topology");
        findings[0].EvidenceRefs.Should().Equal("doc:topology.md#L12");
        findings[0].Severity.Should().Be(FindingSeverity.Warning);
        findings[0].EnforcementTier.Should().Be(FindingEnforcementTier.Advisory);
        findings[0].EnforcementTierStored.Should().BeTrue();
        findings[0].SourceAgent.Should().Be(AgentType.Topology);
        findings[0].WhyThisIsNotGeneric.Should().BeNull();
        findings[0].PrincipalArchitectValue.Should().BeNull();
        findings[0].DecisionConsequence.Should().BeNull();
        findings[1].Message.Should().Be("Keep the other finding");
        findings[1].WhyThisIsNotGeneric.Should().Be("Observed worker topology");
    }

    [Fact]
    public void Deserialize_whole_number_double_insight_density_score_maps_integer()
    {
        const string json = """
                            {
                              "severity": "Warning",
                              "category": "Insight",
                              "enforcementTier": "Advisory",
                              "message": "Dense finding score from agent JSON.",
                              "insightDensityScore": 82.0
                            }
                            """;

        JsonSerializerOptions options = CreateOptions();

        ArchitectureFinding? finding = JsonSerializer.Deserialize<ArchitectureFinding>(json, options);

        finding.Should().NotBeNull();
        finding!.InsightDensityScore.Should().Be(82);
    }

    [Fact]
    public void RoundTrip_preservesInsightDensityFields()
    {
        ArchitectureFinding finding = new()
        {
            Severity = FindingSeverity.Error,
            SourceAgent = AgentType.Compliance,
            Category = "Security",
            Message = "Public ingress on api-gateway without WAF.",
            EvidenceRefs = ["doc:architecture.md#L42"],
            InsightDensityScore = 82,
            Treatment = FindingTreatment.Promote,
            Classification = FindingClassification.DecisionGradeFinding,
            WhyThisIsNotGeneric = "Anchored to the uploaded api-gateway ingress rule.",
            PrincipalArchitectValue = "Blocks a principal-architect sign-off on internet exposure.",
            DecisionConsequence = "Without WAF, the team accepts unfiltered internet attack surface."
        };

        JsonSerializerOptions options = CreateOptions();
        string json = JsonSerializer.Serialize(finding, options);
        ArchitectureFinding? roundTripped = JsonSerializer.Deserialize<ArchitectureFinding>(json, options);

        roundTripped.Should().BeEquivalentTo(finding);
    }

    [Fact]
    public void Deserialize_string_enforcement_tier_maps_advisory()
    {
        const string json = """
                            {
                              "severity": "Warning",
                              "category": "Cost",
                              "message": "Consider reserved capacity for the worker pool.",
                              "enforcementTier": "Advisory"
                            }
                            """;

        JsonSerializerOptions options = CreateOptions();

        ArchitectureFinding? finding = JsonSerializer.Deserialize<ArchitectureFinding>(json, options);

        finding.Should().NotBeNull();
        finding!.EnforcementTier.Should().Be(FindingEnforcementTier.Advisory);
    }

    [Fact]
    public void Deserialize_numeric_enforcement_tier_maps_advisory_ordinal()
    {
        const string json = """
                            {
                              "severity": "Warning",
                              "category": "Cost",
                              "message": "Consider reserved capacity for the worker pool.",
                              "enforcementTier": 1
                            }
                            """;

        JsonSerializerOptions options = CreateOptions();

        ArchitectureFinding? finding = JsonSerializer.Deserialize<ArchitectureFinding>(json, options);

        finding.Should().NotBeNull();
        finding!.EnforcementTier.Should().Be(FindingEnforcementTier.Advisory);
    }

    [Fact]
    public void Deserialize_pascal_case_enforcement_tier_maps_advisory()
    {
        const string json = """
                            {
                              "severity": "Warning",
                              "category": "Cost",
                              "message": "Consider reserved capacity for the worker pool.",
                              "EnforcementTier": "Advisory"
                            }
                            """;

        JsonSerializerOptions options = CreateOptions();

        ArchitectureFinding? finding = JsonSerializer.Deserialize<ArchitectureFinding>(json, options);

        finding.Should().NotBeNull();
        finding!.EnforcementTier.Should().Be(FindingEnforcementTier.Advisory);
    }

    [Fact]
    public void Deserialize_object_evidence_refs_extracts_id_property()
    {
        const string json = """
                            {
                              "severity": "Warning",
                              "category": "Compliance",
                              "enforcementTier": "PolicyViolation",
                              "message": "Policy gap on private endpoints.",
                              "evidenceRefs": [{ "id": "pol-123" }]
                            }
                            """;

        JsonSerializerOptions options = CreateOptions();

        ArchitectureFinding? finding = JsonSerializer.Deserialize<ArchitectureFinding>(json, options);

        finding.Should().NotBeNull();
        finding!.EvidenceRefs.Should().ContainSingle().Which.Should().Be("pol-123");
    }

    [Fact]
    public void Deserialize_omitted_enforcement_tier_leaves_enforcement_tier_unstored()
    {
        const string json = """
                            {
                              "severity": "Warning",
                              "category": "Cost",
                              "message": "Golden agent JSON may omit enforcementTier."
                            }
                            """;

        JsonSerializerOptions options = CreateOptions();

        ArchitectureFinding? finding = JsonSerializer.Deserialize<ArchitectureFinding>(json, options);

        finding.Should().NotBeNull();
        finding!.EnforcementTierStored.Should().BeFalse();
        finding.EnforcementTier.Should().Be(FindingEnforcementTier.PolicyViolation);
    }

    [Fact]
    public void Deserialize_unreadable_enforcement_tier_throws_required()
    {
        const string json = """
                            {
                              "severity": "Warning",
                              "category": "Cost",
                              "message": "Present but unreadable tier must not collapse to PolicyViolation.",
                              "enforcementTier": ""
                            }
                            """;

        JsonSerializerOptions options = CreateOptions();

        Action act = () => JsonSerializer.Deserialize<ArchitectureFinding>(json, options);

        act.Should().Throw<JsonException>()
            .WithMessage("*enforcementTier is required*");
    }

    [Fact]
    public void Deserialize_integer_enforcement_tier_out_of_range_throws()
    {
        const string json = """
                            {
                              "severity": "Warning",
                              "category": "Cost",
                              "message": "Invalid ordinal must not deserialize as PolicyViolation.",
                              "enforcementTier": 99
                            }
                            """;

        JsonSerializerOptions options = CreateOptions();

        Action act = () => JsonSerializer.Deserialize<ArchitectureFinding>(json, options);

        act.Should().Throw<JsonException>()
            .WithMessage("*Unknown finding enforcement tier value*");
    }

    [Fact]
    public void Deserialize_string_numeric_enforcement_tier_out_of_range_throws()
    {
        const string json = """
                            {
                              "severity": "Warning",
                              "category": "Cost",
                              "message": "Invalid string ordinal must not deserialize as PolicyViolation.",
                              "enforcementTier": "99"
                            }
                            """;

        JsonSerializerOptions options = CreateOptions();

        Action act = () => JsonSerializer.Deserialize<ArchitectureFinding>(json, options);

        act.Should().Throw<JsonException>()
            .WithMessage("*Unknown finding enforcement tier value*");
    }

    [Fact]
    public void Deserialize_integer_severity_out_of_range_throws()
    {
        const string json = """
                            {
                              "severity": 99,
                              "category": "Compliance",
                              "enforcementTier": "PolicyViolation",
                              "message": "Invalid ordinal must not deserialize."
                            }
                            """;

        JsonSerializerOptions options = CreateOptions();

        Action act = () => JsonSerializer.Deserialize<ArchitectureFinding>(json, options);

        act.Should().Throw<JsonException>()
            .WithMessage("*Unknown finding severity value*");
    }

    [Fact]
    public void Deserialize_string_numeric_severity_out_of_range_throws()
    {
        const string json = """
                            {
                              "severity": "99",
                              "category": "Compliance",
                              "enforcementTier": "PolicyViolation",
                              "message": "Invalid string ordinal must not deserialize."
                            }
                            """;

        JsonSerializerOptions options = CreateOptions();

        Action act = () => JsonSerializer.Deserialize<ArchitectureFinding>(json, options);

        act.Should().Throw<JsonException>()
            .WithMessage("*Unknown finding severity value*");
    }

    [Fact]
    public void Deserialize_numeric_treatment_maps_promote_ordinal()
    {
        const string json = """
                            {
                              "severity": "Warning",
                              "category": "Security",
                              "enforcementTier": "PolicyViolation",
                              "message": "Promote candidate with numeric treatment.",
                              "treatment": 0
                            }
                            """;

        JsonSerializerOptions options = CreateOptions();

        ArchitectureFinding? finding = JsonSerializer.Deserialize<ArchitectureFinding>(json, options);

        finding.Should().NotBeNull();
        finding!.Treatment.Should().Be(FindingTreatment.Promote);
    }

    [Fact]
    public void Deserialize_pascal_case_treatment_maps_promote()
    {
        const string json = """
                            {
                              "Severity": "Warning",
                              "category": "Security",
                              "EnforcementTier": "PolicyViolation",
                              "message": "PascalCase treatment must map like enforcement tier.",
                              "Treatment": "Promote"
                            }
                            """;

        JsonSerializerOptions options = CreateOptions();

        ArchitectureFinding? finding = JsonSerializer.Deserialize<ArchitectureFinding>(json, options);

        finding.Should().NotBeNull();
        finding!.Severity.Should().Be(FindingSeverity.Warning);
        finding.Treatment.Should().Be(FindingTreatment.Promote);
    }

    [Fact]
    public void Deserialize_integer_treatment_out_of_range_throws()
    {
        const string json = """
                            {
                              "severity": "Warning",
                              "category": "Security",
                              "enforcementTier": "PolicyViolation",
                              "message": "Invalid treatment ordinal must not deserialize.",
                              "treatment": 99
                            }
                            """;

        JsonSerializerOptions options = CreateOptions();

        Action act = () => JsonSerializer.Deserialize<ArchitectureFinding>(json, options);

        act.Should().Throw<JsonException>()
            .WithMessage("*Unknown finding treatment value*");
    }

    [Fact]
    public void Deserialize_string_numeric_treatment_out_of_range_throws()
    {
        const string json = """
                            {
                              "severity": "Warning",
                              "category": "Security",
                              "enforcementTier": "PolicyViolation",
                              "message": "Invalid string treatment ordinal must not deserialize.",
                              "treatment": "99"
                            }
                            """;

        JsonSerializerOptions options = CreateOptions();

        Action act = () => JsonSerializer.Deserialize<ArchitectureFinding>(json, options);

        act.Should().Throw<JsonException>()
            .WithMessage("*Unknown finding treatment value*");
    }

    [Fact]
    public void Deserialize_string_numeric_classification_out_of_range_throws()
    {
        const string json = """
                            {
                              "severity": "Warning",
                              "category": "Security",
                              "enforcementTier": "PolicyViolation",
                              "message": "Invalid string classification ordinal must not deserialize.",
                              "classification": "99"
                            }
                            """;

        JsonSerializerOptions options = CreateOptions();

        Action act = () => JsonSerializer.Deserialize<ArchitectureFinding>(json, options);

        act.Should().Throw<JsonException>()
            .WithMessage("*Unknown finding classification value*");
    }

    [Fact]
    public void Deserialize_unknown_severity_label_throws()
    {
        const string json = """
                            {
                              "severity": "blocker",
                              "category": "Compliance",
                              "enforcementTier": "PolicyViolation",
                              "message": "Unknown severity must not downgrade to Info."
                            }
                            """;

        JsonSerializerOptions options = CreateOptions();

        Action act = () => JsonSerializer.Deserialize<ArchitectureFinding>(json, options);

        act.Should().Throw<JsonException>()
            .WithMessage("*Unknown finding severity value*");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Deserialize_whitespace_only_severity_marks_severity_unstored(string severity)
    {
        string json = $$"""
                        {
                          "severity": "{{severity}}",
                          "category": "Compliance",
                          "enforcementTier": "PolicyViolation",
                          "message": "Partial LLM payload may omit severity."
                        }
                        """;

        JsonSerializerOptions options = CreateOptions();

        ArchitectureFinding? finding = JsonSerializer.Deserialize<ArchitectureFinding>(json, options);

        finding.Should().NotBeNull();
        finding!.SeverityStored.Should().BeFalse();
    }

    [Fact]
    public void Deserialize_pascal_case_description_maps_message()
    {
        const string json = """
                            {
                              "Severity": "High",
                              "Category": "Compliance",
                              "EnforcementTier": "PolicyViolation",
                              "Description": "Private endpoints required."
                            }
                            """;

        JsonSerializerOptions options = CreateOptions();

        ArchitectureFinding? finding = JsonSerializer.Deserialize<ArchitectureFinding>(json, options);

        finding.Should().NotBeNull();
        finding!.Severity.Should().Be(FindingSeverity.Error);
        finding.Category.Should().Be("Compliance");
        finding.Message.Should().Be("Private endpoints required.");
    }

    [Fact]
    public void Deserialize_pascal_case_evidence_refs_extracts_id_property()
    {
        const string json = """
                            {
                              "Severity": "Warning",
                              "Category": "Compliance",
                              "EnforcementTier": "PolicyViolation",
                              "Message": "Policy gap on private endpoints.",
                              "EvidenceRefs": [{ "id": "pol-456" }]
                            }
                            """;

        JsonSerializerOptions options = CreateOptions();

        ArchitectureFinding? finding = JsonSerializer.Deserialize<ArchitectureFinding>(json, options);

        finding.Should().NotBeNull();
        finding!.EvidenceRefs.Should().ContainSingle().Which.Should().Be("pol-456");
    }

    [Fact]
    public void Deserialize_numeric_source_agent_maps_cost_ordinal()
    {
        const string json = """
                            {
                              "severity": "Warning",
                              "category": "Cost",
                              "enforcementTier": "Advisory",
                              "message": "Reserved capacity recommendation.",
                              "sourceAgent": 2
                            }
                            """;

        JsonSerializerOptions options = CreateOptions();

        ArchitectureFinding? finding = JsonSerializer.Deserialize<ArchitectureFinding>(json, options);

        finding.Should().NotBeNull();
        finding!.SourceAgent.Should().Be(AgentType.Cost);
    }

    [Fact]
    public void Deserialize_whole_number_double_source_agent_maps_cost_ordinal()
    {
        const string json = """
                            {
                              "severity": "Warning",
                              "category": "Cost",
                              "enforcementTier": "Advisory",
                              "message": "Reserved capacity recommendation.",
                              "sourceAgent": 2.0
                            }
                            """;

        JsonSerializerOptions options = CreateOptions();

        ArchitectureFinding? finding = JsonSerializer.Deserialize<ArchitectureFinding>(json, options);

        finding.Should().NotBeNull();
        finding!.SourceAgent.Should().Be(AgentType.Cost);
    }

    [Fact]
    public void Deserialize_unknown_source_agent_string_throws()
    {
        const string json = """
                            {
                              "severity": "Warning",
                              "category": "Cost",
                              "enforcementTier": "Advisory",
                              "message": "Invalid source agent label must not deserialize.",
                              "sourceAgent": "bogus"
                            }
                            """;

        JsonSerializerOptions options = CreateOptions();

        Action act = () => JsonSerializer.Deserialize<ArchitectureFinding>(json, options);

        act.Should().Throw<JsonException>()
            .WithMessage("*Unknown source agent value*");
    }

    [Fact]
    public void Deserialize_integer_source_agent_out_of_range_throws()
    {
        const string json = """
                            {
                              "severity": "Warning",
                              "category": "Cost",
                              "enforcementTier": "Advisory",
                              "message": "Invalid source agent ordinal must not deserialize.",
                              "sourceAgent": 99
                            }
                            """;

        JsonSerializerOptions options = CreateOptions();

        Action act = () => JsonSerializer.Deserialize<ArchitectureFinding>(json, options);

        act.Should().Throw<JsonException>()
            .WithMessage("*Unknown source agent value*");
    }

    [Fact]
    public void Deserialize_string_numeric_source_agent_out_of_range_throws()
    {
        const string json = """
                            {
                              "severity": "Warning",
                              "category": "Cost",
                              "enforcementTier": "Advisory",
                              "message": "Invalid string ordinal must not deserialize.",
                              "sourceAgent": "99"
                            }
                            """;

        JsonSerializerOptions options = CreateOptions();

        Action act = () => JsonSerializer.Deserialize<ArchitectureFinding>(json, options);

        act.Should().Throw<JsonException>()
            .WithMessage("*Unknown source agent value*");
    }

    [Fact]
    public void Deserialize_integer_semantic_support_band_out_of_range_throws()
    {
        const string json = """
                            {
                              "severity": "Warning",
                              "category": "Security",
                              "enforcementTier": "PolicyViolation",
                              "message": "Invalid semantic support band ordinal must not deserialize.",
                              "semanticSupportBand": 99
                            }
                            """;

        JsonSerializerOptions options = CreateOptions();

        Action act = () => JsonSerializer.Deserialize<ArchitectureFinding>(json, options);

        act.Should().Throw<JsonException>()
            .WithMessage("*Unknown finding semantic support band value*");
    }

    [Fact]
    public void Deserialize_string_numeric_semantic_support_band_out_of_range_throws()
    {
        const string json = """
                            {
                              "severity": "Warning",
                              "category": "Security",
                              "enforcementTier": "PolicyViolation",
                              "message": "Invalid string semantic support band ordinal must not be ignored.",
                              "semanticSupportBand": "99"
                            }
                            """;

        JsonSerializerOptions options = CreateOptions();

        Action act = () => JsonSerializer.Deserialize<ArchitectureFinding>(json, options);

        act.Should().Throw<JsonException>()
            .WithMessage("*Unknown finding semantic support band value*");
    }

    [Fact]
    public void Deserialize_numeric_semantic_support_band_maps_supported_ordinal()
    {
        const string json = """
                            {
                              "severity": "Warning",
                              "category": "Security",
                              "enforcementTier": "PolicyViolation",
                              "message": "Semantic support band ordinal must map like treatment.",
                              "semanticSupportBand": 0
                            }
                            """;

        JsonSerializerOptions options = CreateOptions();

        ArchitectureFinding? finding = JsonSerializer.Deserialize<ArchitectureFinding>(json, options);

        finding.Should().NotBeNull();
        finding!.SemanticSupportBand.Should().Be(FindingSemanticSupportBand.Supported);
    }

    private static JsonSerializerOptions CreateOptions()
    {
        return new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            Converters = { new ArchitectureFindingJsonConverter() }
        };
    }

    [Theory]
    [InlineData("Warning,Error")]
    [InlineData("Info,Warning")]
    public void Deserialize_rejects_composite_severity_even_when_result_is_defined(string severity)
    {
        string json = "{\"severity\":" + JsonSerializer.Serialize(severity)
            + ",\"enforcementTier\":\"PolicyViolation\",\"message\":\"Finding\"}";

        Action read = () => JsonSerializer.Deserialize<ArchitectureFinding>(json, CreateOptions());
        read.Should().Throw<JsonException>();
    }
}
