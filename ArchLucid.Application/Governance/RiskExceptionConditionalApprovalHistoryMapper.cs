using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;

namespace ArchLucid.Application.Governance;

internal static class RiskExceptionConditionalApprovalHistoryMapper
{
    internal static RiskExceptionConditionalApprovalHistoryView ToView(ConditionalApprovalHistoryRead read) =>
        new(MapStatus(read.Status), read.Basis);

    internal static ConditionalRiskAcceptance.Basis? ToEvaluatorBasis(
        ProjectScopeKey scope,
        ConditionalApprovalHistoryRead read)
    {
        if (read.Status != ConditionalApprovalHistoryStatus.Recorded || read.Basis is not { } basis)
            return null;

        return new ConditionalRiskAcceptance.Basis(
            scope,
            basis.RiskExceptionId,
            basis.FindingId,
            basis.ApproverUserId,
            basis.ApprovedUtc,
            basis.ExpiresUtc,
            basis.PolicyRevision,
            basis.CompensatingControlId,
            basis.ResourceId,
            basis.AcceptedEvidenceReference,
            basis.OriginalSeverity);
    }

    private static RiskExceptionConditionalApprovalHistoryStatus MapStatus(ConditionalApprovalHistoryStatus status) =>
        status switch
        {
            ConditionalApprovalHistoryStatus.NotFound => RiskExceptionConditionalApprovalHistoryStatus.NotFound,
            ConditionalApprovalHistoryStatus.LegacyWithoutConditionalBasis =>
                RiskExceptionConditionalApprovalHistoryStatus.LegacyWithoutConditionalBasis,
            ConditionalApprovalHistoryStatus.Unverified => RiskExceptionConditionalApprovalHistoryStatus.Unverified,
            ConditionalApprovalHistoryStatus.Recorded => RiskExceptionConditionalApprovalHistoryStatus.Recorded,
            _ => RiskExceptionConditionalApprovalHistoryStatus.Unverified,
        };
}