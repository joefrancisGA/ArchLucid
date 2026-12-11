using ArchLucid.Application.InfraEvidence.NsgChangeRemediation;
using ArchLucid.Core.InfraEvidence.NsgChangeRemediation;

using FluentAssertions;

namespace ArchLucid.Application.Tests.InfraEvidence.NsgChangeRemediation;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class NsgChangeRemediationVerificationEvaluatorTests
{
    [Fact]
    public void Evaluate_deny_rule_readback_without_connection_evidence_is_configuration_only()
    {
        NsgChangeRemediationEvidenceV1 evidence = new()
        {
            DenyRuleReadBackMatchesExpected = true,
        };

        NsgChangeRemediationVerificationVerdictV1 verdict = NsgChangeRemediationVerificationEvaluator.Evaluate(evidence);

        verdict.ConfigurationVerifiedOnly.Should().BeTrue();
        verdict.RuleReadback.Should().Be(NsgRemediationVerificationClaimStatus.Verified);
        verdict.NewConnectionsBlocked.Should().Be(NsgRemediationVerificationClaimStatus.Unknown);
        verdict.SessionContainment.Should().Be(NsgRemediationVerificationClaimStatus.Unknown);
        string factualSummary = string.Join(' ', verdict.SummaryLines.Where(line =>
            !line.StartsWith("Do not describe", StringComparison.OrdinalIgnoreCase)));
        factualSummary.Should().NotContainEquivalentOf("access terminated");
    }

    [Fact]
    public void Evaluate_fresh_connection_blocked_with_unknown_sessions_blocks_new_only()
    {
        NsgChangeRemediationEvidenceV1 evidence = new()
        {
            DenyRuleReadBackMatchesExpected = true,
            FreshConnectionBlockedOnTestedPath = true,
            DeclaredSessionScopeSummary = "NSG nsg1 / subnet spoke / TCP 3389",
        };

        NsgChangeRemediationVerificationVerdictV1 verdict = NsgChangeRemediationVerificationEvaluator.Evaluate(evidence);

        verdict.NewConnectionsBlocked.Should().Be(NsgRemediationVerificationClaimStatus.Verified);
        verdict.SessionContainment.Should().Be(NsgRemediationVerificationClaimStatus.Unknown);
        verdict.ConfigurationVerifiedOnly.Should().BeFalse();
        verdict.MissingEvidenceFollowUps.Should().NotBeEmpty();
    }

    [Fact]
    public void Evaluate_blocked_new_connection_and_active_session_reports_both_without_termination_wording()
    {
        NsgChangeRemediationEvidenceV1 evidence = new()
        {
            DenyRuleReadBackMatchesExpected = true,
            FreshConnectionBlockedOnTestedPath = true,
            DeclaredSessionScopeSummary = "NSG nsg1 / subnet spoke / TCP 3389",
            InScopeSessionRemainsActiveAfterChange = true,
        };

        NsgChangeRemediationVerificationVerdictV1 verdict = NsgChangeRemediationVerificationEvaluator.Evaluate(evidence);

        verdict.NewConnectionsBlocked.Should().Be(NsgRemediationVerificationClaimStatus.Verified);
        verdict.SessionContainment.Should().Be(NsgRemediationVerificationClaimStatus.NotVerified);
        verdict.SummaryLines.Should().Contain(line =>
            line.Contains("in-scope session may still be active", StringComparison.OrdinalIgnoreCase));
        string factualSummary = string.Join(' ', verdict.SummaryLines.Where(line =>
            !line.StartsWith("Do not describe", StringComparison.OrdinalIgnoreCase)));
        factualSummary.Should().NotContainEquivalentOf("access terminated");
    }

    [Fact]
    public void Evaluate_trusted_scope_telemetry_with_no_active_sessions_verifies_containment()
    {
        NsgChangeRemediationEvidenceV1 evidence = new()
        {
            DenyRuleReadBackMatchesExpected = true,
            FreshConnectionBlockedOnTestedPath = true,
            DeclaredSessionScopeSummary = "NSG nsg1 / subnet spoke / TCP 3389",
            TrustedEvidenceAccountsForAllSessionsInScope = true,
            InScopeSessionRemainsActiveAfterChange = false,
        };

        NsgChangeRemediationVerificationVerdictV1 verdict = NsgChangeRemediationVerificationEvaluator.Evaluate(evidence);

        verdict.SessionContainment.Should().Be(NsgRemediationVerificationClaimStatus.Verified);
        verdict.SummaryLines.Should().Contain(line =>
            line.Contains("no active sessions remain", StringComparison.OrdinalIgnoreCase));
    }
}