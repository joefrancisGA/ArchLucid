using ArchLucid.Core.InfraEvidence.NsgChangeRemediation;

namespace ArchLucid.Application.InfraEvidence.NsgChangeRemediation;

public static class NsgChangeRemediationVerificationEvaluator
{
    public static NsgChangeRemediationVerificationVerdictV1 Evaluate(NsgChangeRemediationEvidenceV1 evidence)
    {
        ArgumentNullException.ThrowIfNull(evidence);

        NsgRemediationVerificationClaimStatus ruleReadback = ToClaimStatus(evidence.DenyRuleReadBackMatchesExpected);
        NsgRemediationVerificationClaimStatus newConnectionsBlocked = ToClaimStatus(evidence.FreshConnectionBlockedOnTestedPath);
        NsgRemediationVerificationClaimStatus sessionContainment = EvaluateSessionContainment(evidence, out List<string> followUps);

        List<string> summary = BuildSummaryLines(ruleReadback, newConnectionsBlocked, sessionContainment);

        bool configurationVerifiedOnly = ruleReadback == NsgRemediationVerificationClaimStatus.Verified
            && newConnectionsBlocked == NsgRemediationVerificationClaimStatus.Unknown
            && sessionContainment == NsgRemediationVerificationClaimStatus.Unknown;

        return new NsgChangeRemediationVerificationVerdictV1
        {
            RuleReadback = ruleReadback,
            NewConnectionsBlocked = newConnectionsBlocked,
            SessionContainment = sessionContainment,
            ConfigurationVerifiedOnly = configurationVerifiedOnly,
            SummaryLines = summary,
            MissingEvidenceFollowUps = followUps,
        };
    }

    private static NsgRemediationVerificationClaimStatus EvaluateSessionContainment(
        NsgChangeRemediationEvidenceV1 evidence,
        out List<string> followUps)
    {
        followUps = [];

        if (evidence.PartialOrInsufficientSessionTelemetry)
        {
            followUps.Add(
                "Collect trusted post-change telemetry that accounts for every session in the declared scope; partial or silent telemetry does not qualify for containment closure.");

            return NsgRemediationVerificationClaimStatus.Unknown;
        }

        if (evidence.TrustedEvidenceAccountsForAllSessionsInScope == true
            && evidence.InScopeSessionRemainsActiveAfterChange == false)
        {
            return NsgRemediationVerificationClaimStatus.Verified;
        }

        if (evidence.InScopeSessionRemainsActiveAfterChange == true)
        {
            return NsgRemediationVerificationClaimStatus.NotVerified;
        }

        if (!string.IsNullOrWhiteSpace(evidence.DeclaredSessionScopeSummary))
        {
            followUps.Add(
                "Session containment is unknown until trusted post-change evidence accounts for all sessions in the declared scope.");
        }

        return NsgRemediationVerificationClaimStatus.Unknown;
    }

    private static List<string> BuildSummaryLines(
        NsgRemediationVerificationClaimStatus ruleReadback,
        NsgRemediationVerificationClaimStatus newConnectionsBlocked,
        NsgRemediationVerificationClaimStatus sessionContainment)
    {
        List<string> lines = [];

        lines.Add(DescribeAxis("NSG deny rule readback", ruleReadback));

        if (newConnectionsBlocked != NsgRemediationVerificationClaimStatus.Unknown)
            lines.Add(DescribeAxis("New connections on the tested path", newConnectionsBlocked));

        if (sessionContainment != NsgRemediationVerificationClaimStatus.Unknown)
            lines.Add(DescribeAxis("Existing session containment in declared scope", sessionContainment));

        if (ruleReadback == NsgRemediationVerificationClaimStatus.Verified
            && newConnectionsBlocked == NsgRemediationVerificationClaimStatus.Verified
            && sessionContainment == NsgRemediationVerificationClaimStatus.NotVerified)
        {
            lines.Add("Deny rule is in place and new connections on the tested path are blocked; at least one in-scope session may still be active after the change.");
        }

        if (sessionContainment == NsgRemediationVerificationClaimStatus.Verified)
            lines.Add("Trusted post-change evidence shows no active sessions remain in the declared scope.");

        if (sessionContainment != NsgRemediationVerificationClaimStatus.Verified)
            lines.Add("Do not describe this change as access terminated or fully contained.");

        return lines;
    }

    private static string DescribeAxis(string label, NsgRemediationVerificationClaimStatus status) =>
        status switch
        {
            NsgRemediationVerificationClaimStatus.Verified => $"{label}: verified.",
            NsgRemediationVerificationClaimStatus.NotVerified => $"{label}: not verified.",
            _ => $"{label}: unknown (not evidenced).",
        };

    private static NsgRemediationVerificationClaimStatus ToClaimStatus(bool? value) =>
        value switch
        {
            true => NsgRemediationVerificationClaimStatus.Verified,
            false => NsgRemediationVerificationClaimStatus.NotVerified,
            _ => NsgRemediationVerificationClaimStatus.Unknown,
        };
}