using System.Text.Json;

using ArchLucid.Application.InfraEvidence.RemediationPortfolio;

using static ArchLucid.Application.InfraEvidence.RemediationPortfolio.OperationalPlanPreflight;
using static ArchLucid.Application.Tests.InfraEvidence.OperationalPlanTestFixture;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class Fnd122OperationalPlanPreflightOracleHarnessTests
{
    [Fact]
    public void Pinned_preflight_oracle_cases_match_evaluate()
    {
        using JsonDocument document = AssuranceFixtureReader.ReadJson("fnd122", "operational-plan-preflight-oracle-cases.json");
        Assert.Equal(1, document.RootElement.GetProperty("schemaVersion").GetInt32());
        DateTimeOffset at = document.RootElement.GetProperty("evaluationUtc").GetDateTimeOffset();

        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (JsonElement caseRow in document.RootElement.GetProperty("cases").EnumerateArray())
        {
            string id = caseRow.GetProperty("id").GetString()!;
            Assert.True(ids.Add(id), $"Duplicate oracle id '{id}'");

            Dossier dossier = ApplyMutation(caseRow.GetProperty("mutation").GetString()!);
            JsonElement expect = caseRow.GetProperty("expect");
            OperationalPlanPreflight.Advisory result =
                Evaluate(Assert.IsType<AuthorityPin>(PinReviewedDossier(dossier))!, dossier, at);

            Assert.Equal(expect.GetProperty("state").GetString(), result.State.ToString());
            Assert.Equal(expect.GetProperty("authorizesExecution").GetBoolean(), result.AuthorizesExecution);

            if (expect.TryGetProperty("issueCount", out JsonElement issueCount))
                Assert.Equal(issueCount.GetInt32(), result.Issues.Count);

            if (expect.TryGetProperty("issueCode", out JsonElement issueCode))
            {
                string code = issueCode.GetString()!;
                Assert.Contains(result.Issues, issue => issue.Code == code);
            }

            if (expect.TryGetProperty("stageId", out JsonElement stageId))
            {
                string stage = stageId.GetString()!;
                Assert.Contains(result.Issues, issue => issue.StageId == stage);
            }
        }
    }

    private static Dossier ApplyMutation(string mutation)
    {
        Dossier dossier = Build();

        if (mutation == "none")
            return dossier;

        if (mutation == "fail-finish-recovery")
        {
            return dossier with
            {
                Receipts = dossier.Receipts.Select(receipt => receipt.Kind == EvidenceKind.Recovery && receipt.StageId == "finish"
                    ? receipt with { State = EvidenceState.Failed }
                    : receipt).ToArray(),
            };
        }

        if (mutation == "later-stage-incomplete-coverage")
        {
            StageAssessment[] assessments = dossier.Assessments.ToArray();
            StageAssessment later = assessments[1] with { CoverageComplete = false };
            return dossier with { Assessments = [assessments[0], later] };
        }

        if (mutation == "drop-finish-assessment")
            return dossier with { Assessments = [dossier.Assessments[0]] };

        if (mutation == "expire-start-checkpoint")
        {
            return dossier with
            {
                Receipts = dossier.Receipts.Select(receipt => receipt.Kind == EvidenceKind.Checkpoint && receipt.StageId == "start"
                    ? receipt with { ExpiresUtc = Now.AddMinutes(-1) }
                    : receipt).ToArray(),
            };
        }

        throw new ArgumentOutOfRangeException(nameof(mutation), mutation, "Unknown preflight oracle mutation.");
    }
}