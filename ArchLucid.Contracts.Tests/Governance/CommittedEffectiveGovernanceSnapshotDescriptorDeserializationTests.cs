using System.Globalization;
using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Governance.Resolution;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Governance;

[Trait("Category", "Unit")]
public sealed class CommittedEffectiveGovernanceSnapshotDescriptorDeserializationTests
{
    [Fact]
    public void Deserialize_null_list_properties_yields_empty_lists_not_null()
    {
        const string json = """
            {
              "complianceRuleKeys": null,
              "packAssignments": null,
              "coverageAssignments": null
            }
            """;

        CommittedEffectiveGovernanceSnapshotDescriptor? result =
            JsonSerializer.Deserialize<CommittedEffectiveGovernanceSnapshotDescriptor>(json, ContractJson.Default);

        result.Should().NotBeNull();
        result!.ComplianceRuleKeys.Should().NotBeNull().And.BeEmpty();
        result.PackAssignments.Should().NotBeNull().And.BeEmpty();
        result.CoverageAssignments.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_list_properties_yields_empty_lists_and_preserves_rule_set_metadata()
    {
        const string json = """
            {
              "generatedUtc": "2026-03-01T12:00:00Z",
              "ruleSetId": "baseline",
              "ruleSetVersion": "3.0.0",
              "ruleSetHash": "sha256:abc",
              "complianceRuleKeyCount": 0,
              "conflictCount": 0,
              "hasEffectivePolicy": false
            }
            """;

        CommittedEffectiveGovernanceSnapshotDescriptor? result =
            JsonSerializer.Deserialize<CommittedEffectiveGovernanceSnapshotDescriptor>(json, ContractJson.Default);

        result.Should().NotBeNull();
        DateTime expectedGeneratedUtc = DateTime.Parse(
            "2026-03-01T12:00:00Z",
            CultureInfo.InvariantCulture,
            DateTimeStyles.RoundtripKind);
        result!.GeneratedUtc.Should().Be(expectedGeneratedUtc);
        result.RuleSetId.Should().Be("baseline");
        result.RuleSetVersion.Should().Be("3.0.0");
        result.RuleSetHash.Should().Be("sha256:abc");
        result.ComplianceRuleKeyCount.Should().Be(0);
        result.ConflictCount.Should().Be(0);
        result.HasEffectivePolicy.Should().BeFalse();
        result.ComplianceRuleKeys.Should().NotBeNull().And.BeEmpty();
        result.PackAssignments.Should().NotBeNull().And.BeEmpty();
        result.CoverageAssignments.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_round_trips_pack_and_coverage_assignment_snapshots()
    {
        const string json = """
            {
              "generatedUtc": "2026-04-15T08:30:00Z",
              "ruleSetId": "eu-sovereign",
              "ruleSetVersion": "1.2.0",
              "ruleSetHash": "sha256:def",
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
              ]
            }
            """;

        CommittedEffectiveGovernanceSnapshotDescriptor? result =
            JsonSerializer.Deserialize<CommittedEffectiveGovernanceSnapshotDescriptor>(json, ContractJson.Default);

        result.Should().NotBeNull();
        result!.ComplianceRuleKeys.Should().ContainSingle("logging.retention");
        result.PackAssignments.Should().ContainSingle();
        result.PackAssignments[0].PolicyPackVersion.Should().Be("2.1.0");
        result.CoverageAssignments.Should().ContainSingle();
        result.CoverageAssignments[0].QualityDimension.Should().Be("Security");

        string roundTrip = JsonSerializer.Serialize(result, ContractJson.Default);
        CommittedEffectiveGovernanceSnapshotDescriptor? restored =
            JsonSerializer.Deserialize<CommittedEffectiveGovernanceSnapshotDescriptor>(roundTrip, ContractJson.Default);

        restored.Should().NotBeNull();
        restored!.RuleSetHash.Should().Be(result.RuleSetHash);
        restored.ComplianceRuleKeys.Should().Equal(result.ComplianceRuleKeys);

        restored.PackAssignments.Should().HaveCount(1);
        restored.PackAssignments[0].PolicyPackId.Should().Be(result.PackAssignments[0].PolicyPackId);
        restored.PackAssignments[0].PolicyPackVersion.Should().Be(result.PackAssignments[0].PolicyPackVersion);
        restored.PackAssignments[0].ScopeLevel.Should().Be(result.PackAssignments[0].ScopeLevel);

        restored.CoverageAssignments.Should().HaveCount(1);
        restored.CoverageAssignments[0].PolicyPackId.Should().Be(result.CoverageAssignments[0].PolicyPackId);
        restored.CoverageAssignments[0].PolicyPackVersion.Should().Be(result.CoverageAssignments[0].PolicyPackVersion);
        restored.CoverageAssignments[0].CoverageType.Should().Be(result.CoverageAssignments[0].CoverageType);
        restored.CoverageAssignments[0].SelectionState.Should().Be(result.CoverageAssignments[0].SelectionState);
        restored.CoverageAssignments[0].QualityDimension.Should().Be(result.CoverageAssignments[0].QualityDimension);

        restored.HasEffectivePolicy.Should().BeTrue();
    }
}