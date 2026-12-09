using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Governance.Resolution;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Governance;

[Trait("Category", "Unit")]
public sealed class CommittedGovernancePackAssignmentSnapshotDeserializationTests
{
    [Fact]
    public void Deserialize_null_compliance_rule_keys_yields_empty_list_not_null()
    {
        const string json = """
            {
              "complianceRuleKeys": null
            }
            """;

        CommittedGovernancePackAssignmentSnapshot? result =
            JsonSerializer.Deserialize<CommittedGovernancePackAssignmentSnapshot>(json, ContractJson.Default);

        result.Should().NotBeNull();
        result!.ComplianceRuleKeys.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_omitted_compliance_rule_keys_preserves_pack_identity()
    {
        const string json = """
            {
              "policyPackId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
              "policyPackVersion": "2.1.0",
              "scopeLevel": "Project",
              "evaluationOutcome": "Pass"
            }
            """;

        CommittedGovernancePackAssignmentSnapshot? result =
            JsonSerializer.Deserialize<CommittedGovernancePackAssignmentSnapshot>(json, ContractJson.Default);

        result.Should().NotBeNull();
        result!.PolicyPackId.Should().Be(Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"));
        result.PolicyPackVersion.Should().Be("2.1.0");
        result.ScopeLevel.Should().Be(GovernanceScopeLevel.Project);
        result.EvaluationOutcome.Should().Be("Pass");
        result.ComplianceRuleKeys.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_round_trips_compliance_rule_keys()
    {
        const string json = """
            {
              "policyPackId": "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
              "policyPackVersion": "3.0.1",
              "scopeLevel": "Organization",
              "evaluationOutcome": null,
              "complianceRuleKeys": [ "logging.retention", "network.encryption" ]
            }
            """;

        CommittedGovernancePackAssignmentSnapshot? result =
            JsonSerializer.Deserialize<CommittedGovernancePackAssignmentSnapshot>(json, ContractJson.Default);

        result.Should().NotBeNull();
        result!.ComplianceRuleKeys.Should().Equal("logging.retention", "network.encryption");
        result.ScopeLevel.Should().Be(GovernanceScopeLevel.Organization);

        string roundTrip = JsonSerializer.Serialize(result, ContractJson.Default);
        CommittedGovernancePackAssignmentSnapshot? restored =
            JsonSerializer.Deserialize<CommittedGovernancePackAssignmentSnapshot>(roundTrip, ContractJson.Default);

        restored.Should().NotBeNull();
        restored!.PolicyPackId.Should().Be(result.PolicyPackId);
        restored.PolicyPackVersion.Should().Be(result.PolicyPackVersion);
        restored.ComplianceRuleKeys.Should().Equal(result.ComplianceRuleKeys);
        restored.EvaluationOutcome.Should().BeNull();
    }
}
