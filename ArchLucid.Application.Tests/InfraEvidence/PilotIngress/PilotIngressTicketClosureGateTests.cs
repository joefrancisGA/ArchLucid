using ArchLucid.Application.InfraEvidence.PilotIngress;
using ArchLucid.Core.InfraEvidence.PilotIngress;

using FluentAssertions;

namespace ArchLucid.Application.Tests.InfraEvidence.PilotIngress;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
[Trait("FND", "201")]
public sealed class PilotIngressTicketClosureGateTests
{
    private static readonly Guid FindingId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid InstanceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly DateTime DecidedUtc = new(2026, 12, 10, 20, 0, 0, DateTimeKind.Utc);

    private static readonly PilotIngressPathIdentityV1 Original = new()
    {
        PathId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
        CanonicalHopHashHex = new string('a', 64),
        IngressCloudResourceId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd"),
    };

    [Fact]
    public void Evaluate_allows_closure_when_blocked_with_trusted_complete_fresh_proof()
    {
        PathAnalysisEvidenceRecordV1 evidence = BuildEvidence(
            Original,
            PathAnalysisCompletionStateV1.TrustedComplete,
            PathAnalysisResultV1.Blocked,
            evidenceFresh: true);

        PilotTicketClosureDecisionV1 decision = new PilotIngressTicketClosureGate().Evaluate(
            FindingId,
            InstanceId,
            Original,
            evidence,
            remediationVerificationPassed: true,
            executionCapturedUtc: DecidedUtc.AddMinutes(-5),
            verificationCapturedUtc: DecidedUtc,
            DecidedUtc);

        decision.AutomaticClosureAllowed.Should().BeTrue();
        decision.AcceptedEvidenceReferences.Should().NotBeEmpty();
    }

    [Theory]
    [InlineData(PathAnalysisResultV1.Reachable, PilotTicketClosureDenialCodes.PathStillReachable)]
    [InlineData(PathAnalysisResultV1.Inconclusive, PilotTicketClosureDenialCodes.ProofInconclusive)]
    public void Evaluate_denies_when_result_not_blocked(PathAnalysisResultV1 result, string expectedCode)
    {
        PathAnalysisEvidenceRecordV1 evidence = BuildEvidence(
            Original,
            PathAnalysisCompletionStateV1.TrustedComplete,
            result,
            evidenceFresh: true);

        PilotTicketClosureDecisionV1 decision = new PilotIngressTicketClosureGate().Evaluate(
            FindingId,
            InstanceId,
            Original,
            evidence,
            remediationVerificationPassed: true,
            executionCapturedUtc: DecidedUtc.AddMinutes(-5),
            verificationCapturedUtc: DecidedUtc,
            DecidedUtc);

        decision.AutomaticClosureAllowed.Should().BeFalse();
        decision.DenialCode.Should().Be(expectedCode);
    }

    [Fact]
    public void Evaluate_denies_when_path_identity_differs()
    {
        PilotIngressPathIdentityV1 wrongLb = new()
        {
            PathId = Original.PathId,
            CanonicalHopHashHex = new string('b', 64),
        };

        PathAnalysisEvidenceRecordV1 evidence = BuildEvidence(
            wrongLb,
            PathAnalysisCompletionStateV1.TrustedComplete,
            PathAnalysisResultV1.Blocked,
            evidenceFresh: true);

        PilotTicketClosureDecisionV1 decision = new PilotIngressTicketClosureGate().Evaluate(
            FindingId,
            InstanceId,
            Original,
            evidence,
            remediationVerificationPassed: true,
            executionCapturedUtc: DecidedUtc.AddMinutes(-5),
            verificationCapturedUtc: DecidedUtc,
            DecidedUtc);

        decision.DenialCode.Should().Be(PilotTicketClosureDenialCodes.ProofDifferentIngressPath);
    }

    [Fact]
    public void Mutated_path_identity_guard_fails_wrong_path_regression()
    {
        PilotIngressTicketClosureGate strictGate = new();
        PilotIngressTicketClosureGate mutatedGate = new((_, _) => true);

        PathAnalysisEvidenceRecordV1 wrongPathEvidence = BuildEvidence(
            new PilotIngressPathIdentityV1 { PathId = Original.PathId, CanonicalHopHashHex = new string('f', 64) },
            PathAnalysisCompletionStateV1.TrustedComplete,
            PathAnalysisResultV1.Blocked,
            evidenceFresh: true);

        PilotTicketClosureDecisionV1 strictDecision = strictGate.Evaluate(
            FindingId,
            InstanceId,
            Original,
            wrongPathEvidence,
            remediationVerificationPassed: true,
            executionCapturedUtc: DecidedUtc.AddMinutes(-5),
            verificationCapturedUtc: DecidedUtc,
            DecidedUtc);

        PilotTicketClosureDecisionV1 mutatedDecision = mutatedGate.Evaluate(
            FindingId,
            InstanceId,
            Original,
            wrongPathEvidence,
            remediationVerificationPassed: true,
            executionCapturedUtc: DecidedUtc.AddMinutes(-5),
            verificationCapturedUtc: DecidedUtc,
            DecidedUtc);

        strictDecision.AutomaticClosureAllowed.Should().BeFalse();
        mutatedDecision.AutomaticClosureAllowed.Should().BeTrue(
            "isolated mutation demonstrates guard bypass would incorrectly close");
    }

    private static PathAnalysisEvidenceRecordV1 BuildEvidence(
        PilotIngressPathIdentityV1 identity,
        PathAnalysisCompletionStateV1 completion,
        PathAnalysisResultV1 result,
        bool evidenceFresh) =>
        new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
            FindingId = FindingId,
            IngressPathIdentity = identity,
            AnalysisSnapshotId = Guid.NewGuid(),
            ObservationUtc = DecidedUtc,
            Completion = completion,
            Result = result,
            EvidenceFresh = evidenceFresh,
            EvidenceReferences = ["security-evidence-path:test"],
        };
}