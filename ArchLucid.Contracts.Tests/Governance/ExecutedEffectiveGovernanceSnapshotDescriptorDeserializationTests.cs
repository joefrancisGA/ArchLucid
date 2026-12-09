using System.Globalization;
using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Governance.Resolution;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Governance;

[Trait("Category", "Unit")]
public sealed class ExecutedEffectiveGovernanceSnapshotDescriptorDeserializationTests
{
    [Fact]
    public void Deserialize_null_list_properties_yields_empty_lists_not_null()
    {
        const string json = """
            {
              "complianceRuleKeys": null,
              "packAssignments": null,
              "coverageAssignments": null,
              "notAssessedQualityDimensions": null
            }
            """;

        ExecutedEffectiveGovernanceSnapshotDescriptor? result =
            JsonSerializer.Deserialize<ExecutedEffectiveGovernanceSnapshotDescriptor>(json, ContractJson.Default);

        result.Should().NotBeNull();
        result!.ComplianceRuleKeys.Should().NotBeNull().And.BeEmpty();
        result.PackAssignments.Should().NotBeNull().And.BeEmpty();
        result.CoverageAssignments.Should().NotBeNull().And.BeEmpty();
        result.NotAssessedQualityDimensions.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_lists_preserve_execute_time_metadata()
    {
        const string json = """
            {
              "generatedUtc": "2026-07-01T11:00:00Z",
              "focusedPilotModeEnabled": true,
              "cloudProvider": "Azure",
              "complianceRuleKeyCount": 0,
              "conflictCount": 0,
              "hasEffectivePolicy": false,
              "requestFingerprintHex": "abc123",
              "governanceAssignmentsHashHex": "def456"
            }
            """;

        ExecutedEffectiveGovernanceSnapshotDescriptor? result =
            JsonSerializer.Deserialize<ExecutedEffectiveGovernanceSnapshotDescriptor>(json, ContractJson.Default);

        result.Should().NotBeNull();
        DateTime expectedGeneratedUtc = DateTime.Parse(
            "2026-07-01T11:00:00Z",
            CultureInfo.InvariantCulture,
            DateTimeStyles.RoundtripKind);
        result!.GeneratedUtc.Should().Be(expectedGeneratedUtc);
        result.FocusedPilotModeEnabled.Should().BeTrue();
        result.CloudProvider.Should().Be("Azure");
        result.RequestFingerprintHex.Should().Be("abc123");
        result.GovernanceAssignmentsHashHex.Should().Be("def456");
        result.ComplianceRuleKeys.Should().NotBeNull().And.BeEmpty();
        result.PackAssignments.Should().NotBeNull().And.BeEmpty();
        result.CoverageAssignments.Should().NotBeNull().And.BeEmpty();
        result.NotAssessedQualityDimensions.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_round_trips_assignments_and_not_assessed_dimensions()
    {
        const string json = """
            {
              "generatedUtc": "2026-07-02T16:45:00Z",
              "focusedPilotModeEnabled": false,
              "cloudProvider": "Azure",
              "complianceRuleKeyCount": 1,
              "complianceRuleKeys": [ "logging.retention" ],
              "conflictCount": 0,
              "hasEffectivePolicy": true,
              "packAssignments": [
                {
                  "policyPackId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
                  "policyPackVersion": "2.1.0",
                  "scopeLevel": "Project"
                }
              ],
              "coverageAssignments": [
                {
                  "policyPackId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
                  "policyPackVersion": "2.1.0",
                  "coverageType": "QualityDimension",
                  "selectionState": "Included",
                  "qualityDimension": "Security"
                }
              ],
              "notAssessedQualityDimensions": [
                {
                  "qualityDimension": "Cost",
                  "reason": "Outside focused pilot scope"
                }
              ]
            }
            """;

        ExecutedEffectiveGovernanceSnapshotDescriptor? result =
            JsonSerializer.Deserialize<ExecutedEffectiveGovernanceSnapshotDescriptor>(json, ContractJson.Default);

        result.Should().NotBeNull();
        result!.ComplianceRuleKeys.Should().ContainSingle("logging.retention");
        result.PackAssignments.Should().ContainSingle();
        result.PackAssignments[0].PolicyPackVersion.Should().Be("2.1.0");
        result.CoverageAssignments.Should().ContainSingle();
        result.CoverageAssignments[0].SelectionState.Should().Be("Included");
        result.NotAssessedQualityDimensions.Should().ContainSingle();
        result.NotAssessedQualityDimensions[0].QualityDimension.Should().Be("Cost");
        result.NotAssessedQualityDimensions[0].Reason.Should().Be("Outside focused pilot scope");

        string roundTrip = JsonSerializer.Serialize(result, ContractJson.Default);
        ExecutedEffectiveGovernanceSnapshotDescriptor? restored =
            JsonSerializer.Deserialize<ExecutedEffectiveGovernanceSnapshotDescriptor>(roundTrip, ContractJson.Default);

        restored.Should().NotBeNull();
        restored!.HasEffectivePolicy.Should().BeTrue();
        restored.ComplianceRuleKeys.Should().Equal(result.ComplianceRuleKeys);
        restored.PackAssignments.Should().HaveCount(1);
        restored.CoverageAssignments.Should().HaveCount(1);
        restored.NotAssessedQualityDimensions.Should().HaveCount(1);
        restored.NotAssessedQualityDimensions[0].Reason.Should().Be(result.NotAssessedQualityDimensions[0].Reason);
    }
}
