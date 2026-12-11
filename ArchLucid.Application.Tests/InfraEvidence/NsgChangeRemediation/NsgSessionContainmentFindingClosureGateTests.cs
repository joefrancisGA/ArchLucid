using ArchLucid.Application.InfraEvidence.NsgChangeRemediation;
using ArchLucid.Core.InfraEvidence.NsgChangeRemediation;

using FluentAssertions;

namespace ArchLucid.Application.Tests.InfraEvidence.NsgChangeRemediation;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class NsgSessionContainmentFindingClosureGateTests
{
    private static readonly Guid FindingId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid InstanceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly DateTime DecidedUtc = new(2026, 12, 11, 12, 0, 0, DateTimeKind.Utc);

    private readonly NsgSessionContainmentFindingClosureGate _gate = new();

    [Fact]
    public void Evaluate_allows_closure_when_session_containment_verified()
    {
        NsgChangeRemediationVerificationVerdictV1 verdict = NsgChangeRemediationVerificationEvaluator.Evaluate(new()
        {
            DenyRuleReadBackMatchesExpected = true,
            DeclaredSessionScopeSummary = "scope",
            TrustedEvidenceAccountsForAllSessionsInScope = true,
            InScopeSessionRemainsActiveAfterChange = false,
        });

        NsgSessionContainmentClosureDecisionV1 decision = _gate.Evaluate(
            FindingId,
            InstanceId,
            verdict,
            remediationVerificationPassed: true,
            DecidedUtc);

        decision.AutomaticClosureAllowed.Should().BeTrue();
    }

    [Fact]
    public void Evaluate_denies_closure_when_new_connections_blocked_but_containment_unknown()
    {
        NsgChangeRemediationVerificationVerdictV1 verdict = NsgChangeRemediationVerificationEvaluator.Evaluate(new()
        {
            DenyRuleReadBackMatchesExpected = true,
            FreshConnectionBlockedOnTestedPath = true,
            DeclaredSessionScopeSummary = "scope",
        });

        NsgSessionContainmentClosureDecisionV1 decision = _gate.Evaluate(
            FindingId,
            InstanceId,
            verdict,
            remediationVerificationPassed: true,
            DecidedUtc);

        decision.AutomaticClosureAllowed.Should().BeFalse();
        decision.DenialCode.Should().Be(NsgSessionContainmentClosureDenialCodes.InsufficientSessionTelemetry);
    }

    [Fact]
    public void Evaluate_denies_closure_when_active_session_remains()
    {
        NsgChangeRemediationVerificationVerdictV1 verdict = NsgChangeRemediationVerificationEvaluator.Evaluate(new()
        {
            FreshConnectionBlockedOnTestedPath = true,
            InScopeSessionRemainsActiveAfterChange = true,
            DeclaredSessionScopeSummary = "scope",
        });

        NsgSessionContainmentClosureDecisionV1 decision = _gate.Evaluate(
            FindingId,
            InstanceId,
            verdict,
            remediationVerificationPassed: true,
            DecidedUtc);

        decision.AutomaticClosureAllowed.Should().BeFalse();
        decision.DenialCode.Should().Be(NsgSessionContainmentClosureDenialCodes.SessionStillActive);
    }
}