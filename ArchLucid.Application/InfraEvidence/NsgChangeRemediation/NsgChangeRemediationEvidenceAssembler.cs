using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.InfraEvidence.NsgChangeRemediation;

namespace ArchLucid.Application.InfraEvidence.NsgChangeRemediation;

public static class NsgChangeRemediationEvidenceAssembler
{
    public static NsgChangeRemediationEvidenceV1 Assemble(
        NsgChangeRemediationEvidenceV1? supplemental,
        bool? ruleReadbackVerifiedFromInventory)
    {
        NsgChangeRemediationEvidenceV1 baseline = supplemental ?? new NsgChangeRemediationEvidenceV1();

        return new NsgChangeRemediationEvidenceV1
        {
            DenyRuleReadBackMatchesExpected = baseline.DenyRuleReadBackMatchesExpected ?? ruleReadbackVerifiedFromInventory,
            FreshConnectionBlockedOnTestedPath = baseline.FreshConnectionBlockedOnTestedPath,
            DeclaredSessionScopeSummary = baseline.DeclaredSessionScopeSummary,
            TrustedEvidenceAccountsForAllSessionsInScope = baseline.TrustedEvidenceAccountsForAllSessionsInScope,
            InScopeSessionRemainsActiveAfterChange = baseline.InScopeSessionRemainsActiveAfterChange,
            PartialOrInsufficientSessionTelemetry = baseline.PartialOrInsufficientSessionTelemetry,
        };
    }

    public static bool PatternUsesInventoryRuleReadback(RemediationPatternVersionContent? content) =>
        content?.Execution?.VerificationQueries
            .Any(query => query.Trim().StartsWith("property:", StringComparison.OrdinalIgnoreCase)) == true;
}