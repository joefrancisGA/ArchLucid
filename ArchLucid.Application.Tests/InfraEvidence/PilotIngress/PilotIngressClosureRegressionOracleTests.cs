using System.Text.Json;

using ArchLucid.Application.InfraEvidence.PilotIngress;
using ArchLucid.Application.Tests.InfraEvidence;
using ArchLucid.Core.InfraEvidence.PilotIngress;

using FluentAssertions;

namespace ArchLucid.Application.Tests.InfraEvidence.PilotIngress;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
[Trait("FND", "202")]
public sealed class PilotIngressClosureRegressionOracleTests
{
    private static readonly Guid FindingId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid InstanceId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly DateTime DecidedUtc = new(2026, 12, 10, 21, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Oracle_fixture_varies_one_condition_per_row()
    {
        using JsonDocument document = AssuranceFixtureReader.ReadJson("fnd202", "closure-regression-oracle-cases.json");
        PilotIngressTicketClosureGate gate = new();

        foreach (JsonElement caseRow in document.RootElement.GetProperty("cases").EnumerateArray())
        {
            string id = caseRow.GetProperty("id").GetString()!;
            PilotIngressPathIdentityV1 original = Identity(caseRow, "originalHash");
            PilotIngressPathIdentityV1 evidenceIdentity = Identity(caseRow, "evidenceHash");

            PathAnalysisEvidenceRecordV1 evidence = new()
            {
                TenantId = Guid.NewGuid(),
                WorkspaceId = Guid.NewGuid(),
                ProjectId = Guid.NewGuid(),
                FindingId = FindingId,
                IngressPathIdentity = evidenceIdentity,
                AnalysisSnapshotId = Guid.NewGuid(),
                ObservationUtc = DecidedUtc,
                Completion = Enum.Parse<PathAnalysisCompletionStateV1>(caseRow.GetProperty("completion").GetString()!),
                Result = Enum.Parse<PathAnalysisResultV1>(caseRow.GetProperty("result").GetString()!),
                EvidenceFresh = caseRow.GetProperty("evidenceFresh").GetBoolean(),
                EvidenceReferences = ["security-evidence-path:oracle"],
            };

            bool verificationPassed = caseRow.GetProperty("verificationPassed").GetBoolean();
            bool expectAllowed = caseRow.GetProperty("expectAllowed").GetBoolean();

            PilotTicketClosureDecisionV1 decision = gate.Evaluate(
                FindingId,
                InstanceId,
                original,
                evidence,
                verificationPassed,
                executionCapturedUtc: DecidedUtc.AddMinutes(-10),
                verificationCapturedUtc: DecidedUtc,
                DecidedUtc);

            decision.AutomaticClosureAllowed.Should().Be(expectAllowed, $"case {id}");

            if (caseRow.TryGetProperty("expectDenialCode", out JsonElement denial))
                decision.DenialCode.Should().Be(denial.GetString(), $"case {id}");
        }
    }

    [Fact]
    public void Persisted_verification_json_blocks_close_when_decision_denies()
    {
        PilotTicketClosureDecisionV1 denied = new()
        {
            FindingId = FindingId,
            InstanceId = InstanceId,
            AutomaticClosureAllowed = false,
            DenialCode = PilotTicketClosureDenialCodes.ProofDifferentIngressPath,
            OperatorMessage = "Proof is for a different ingress path.",
            DecidedUtc = DecidedUtc,
        };

        string json = PilotIngressVerificationResultJson.Augment(
            """{"passed":true,"failures":[]}""",
            pathAnalysisEvidence: null,
            denied);

        PilotIngressCloseAuthorization.TryAuthorizeAutomaticClose(json, out string? failure)
            .Should().BeFalse();
        failure.Should().Contain("different ingress path");
    }

    private static PilotIngressPathIdentityV1 Identity(JsonElement caseRow, string propertyName) =>
        new()
        {
            PathId = Guid.Parse("33333333-3333-3333-3333-333333333333"),
            CanonicalHopHashHex = caseRow.GetProperty(propertyName).GetString()!,
        };

}