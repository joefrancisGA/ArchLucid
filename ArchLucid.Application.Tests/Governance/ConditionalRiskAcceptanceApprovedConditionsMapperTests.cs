using ArchLucid.Application.Governance;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Governance;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class ConditionalRiskAcceptanceApprovedConditionsMapperTests
{
    [Fact]
    public void Maps_rule_prefixed_policy_limits_with_default_material_increase()
    {
        RiskExceptionConditionalApprovalBasis basis = CreateBasis(
            originalExposure: "primary, secondary",
            policyLimitReference: "rule:waiver-maximum");

        ConditionalRiskAcceptanceConditionValidity.ApprovedConditions? conditions =
            ConditionalRiskAcceptanceApprovedConditionsMapper.TryMap(basis);

        conditions.Should().NotBeNull();
        conditions!.BaselineRisk.Should().Be(10);
        conditions.MaterialIncrease.Should().Be(5);
        conditions.ControlRequired.Should().BeTrue();
        conditions.Surface.Should().Contain(["primary", "secondary"]);
    }

    [Fact]
    public void Returns_null_when_exposure_is_empty()
    {
        RiskExceptionConditionalApprovalBasis basis = CreateBasis(
            originalExposure: "",
            policyLimitReference: "rule:waiver-maximum");

        ConditionalRiskAcceptanceApprovedConditionsMapper.TryMap(basis).Should().BeNull();
    }

    private static RiskExceptionConditionalApprovalBasis CreateBasis(
        string originalExposure,
        string policyLimitReference) =>
        new(
            SchemaVersion: 1,
            Revision: 1,
            PreviousRevision: null,
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            FindingId: "finding-a",
            OwnerUserId: "owner",
            ApproverUserId: "approver",
            ApprovalReceiptId: Guid.NewGuid(),
            ApprovedUtc: DateTimeOffset.UtcNow.AddDays(-1),
            ExpiresUtc: DateTimeOffset.UtcNow.AddDays(30),
            PolicyRevision: "p1",
            PolicyLimitReference: policyLimitReference,
            BusinessJustification: "justification",
            OriginalSeverity: FindingSeverity.Warning,
            OriginalExposure: originalExposure,
            AssetCriticality: "high",
            AcceptedEvidenceReference: "evidence://1",
            AcceptedEvidenceSha256: new string('a', 64),
            CompensatingControlId: "control-a",
            ResourceId: Guid.NewGuid());
}