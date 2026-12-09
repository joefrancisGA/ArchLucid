using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Governance;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.Governance;

[Trait("Category", "Unit")]
public sealed class PreFinalizeChecklistItemPolicyPackCoverageProofTests
{
    [Fact]
    public void Serialize_and_deserialize_policy_pack_coverage_proof_payload()
    {
        PreFinalizeChecklistItem item = new()
        {
            ItemId = "policy-pack-coverage-proof",
            Title = "Policy pack evaluation coverage",
            Status = PreFinalizeChecklistItemStatus.Advisory,
            Count = 1,
            PolicyPackCoverageProof = new PolicyPackCoverageProofChecklistPayload
            {
                Headline = "1 assigned pack(s) lack evaluation proof.",
                UnprovenAgentRules =
                [
                    new PolicyPackCoverageProofUnprovenAgentRuleRow
                    {
                        RuleId = "agent-registry-001",
                        ProofKind = "GPI manifest",
                        Reason = "missing surface",
                    },
                ],
            },
        };

        string json = JsonSerializer.Serialize(item, ContractJson.Default);
        PreFinalizeChecklistItem roundTrip =
            JsonSerializer.Deserialize<PreFinalizeChecklistItem>(json, ContractJson.Default)!;

        roundTrip.PolicyPackCoverageProof.Should().NotBeNull();
        roundTrip.PolicyPackCoverageProof!.UnprovenAgentRules.Should().ContainSingle(row =>
            row.RuleId == "agent-registry-001" && row.ProofKind == "GPI manifest");
    }
}