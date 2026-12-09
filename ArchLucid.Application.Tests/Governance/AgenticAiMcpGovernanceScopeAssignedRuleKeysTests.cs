using ArchLucid.Application.Governance.AgenticAiMcp;
using ArchLucid.Contracts.Governance.Resolution;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Category", "Unit")]
public sealed class AgenticAiMcpGovernanceScopeAssignedRuleKeysTests
{
    [Fact]
    public void TryGetFirstAgenticPolicyPackId_returns_null_when_no_agent_assignment()
    {
        string scopeJson = ExecutedEffectiveGovernanceSnapshotJson.Serialize(new ExecutedEffectiveGovernanceSnapshotDescriptor
        {
            PackAssignments =
            [
                new CommittedGovernancePackAssignmentSnapshot
                {
                    PolicyPackId = Guid.NewGuid(),
                    PolicyPackVersion = "1.0.0",
                    ComplianceRuleKeys = ["soc2-001"],
                },
            ],
        });

        AgenticAiMcpGovernanceScopeAssignedRuleKeys.TryGetFirstAgenticPolicyPackId(scopeJson).Should().BeNull();
    }

    [Fact]
    public void TryGetFirstAgenticPolicyPackId_returns_pack_id_for_agent_assignment()
    {
        Guid packId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
        string scopeJson = ExecutedEffectiveGovernanceSnapshotJson.Serialize(new ExecutedEffectiveGovernanceSnapshotDescriptor
        {
            PackAssignments =
            [
                new CommittedGovernancePackAssignmentSnapshot
                {
                    PolicyPackId = packId,
                    PolicyPackVersion = "1.1.0",
                    ComplianceRuleKeys = ["agent-registry-001"],
                },
            ],
        });

        AgenticAiMcpGovernanceScopeAssignedRuleKeys.TryGetFirstAgenticPolicyPackId(scopeJson)
            .Should()
            .Be(packId);
    }
}