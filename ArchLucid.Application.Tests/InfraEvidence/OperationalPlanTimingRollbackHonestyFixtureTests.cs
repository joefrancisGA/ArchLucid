using System.Text.Json;

using ArchLucid.Application.InfraEvidence.RemediationPortfolio;

using ArchLucid.Core.Scoping;

using static ArchLucid.Application.InfraEvidence.RemediationInstances.RemediationTimingReadiness;
using static ArchLucid.Application.InfraEvidence.RemediationPortfolio.OperationalPlanPreflight;
using static ArchLucid.Application.Tests.InfraEvidence.OperationalPlanTestFixture;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class OperationalPlanTimingRollbackHonestyFixtureTests
{
    [Fact]
    public void Pinned_negative_controls_match_honesty_predicate_and_preflight_state()
    {
        using JsonDocument document = AssuranceFixtureReader.ReadJson("fnd122", "rollback-readiness-negative-controls.json");
        Assert.Equal(1, document.RootElement.GetProperty("schemaVersion").GetInt32());

        foreach (JsonElement control in document.RootElement.GetProperty("controls").EnumerateArray())
        {
            string id = control.GetProperty("id").GetString()!;
            JsonElement expect = control.GetProperty("expect");
            bool dossierRecoveryEstablished = expect.GetProperty("dossierRecoveryEstablished").GetBoolean();
            bool timingAndRollbackReady = expect.GetProperty("timingAndRollbackReady").GetBoolean();
            bool honestyHolds = expect.GetProperty("honestyHolds").GetBoolean();

            Assert.Equal(
                honestyHolds,
                OperationalPlanTimingRollbackHonesty.RecoveryReceiptEstablishedButExecutionNotReady(
                    dossierRecoveryEstablished, timingAndRollbackReady));

            if (id == "preflight-pass-without-signed-rehearsal")
            {
                Dossier dossier = Build();
                OperationalPlanPreflight.Advisory preflight = Evaluate(
                    Assert.IsType<AuthorityPin>(PinReviewedDossier(dossier)),
                    dossier,
                    Now);
                Assert.Equal(expect.GetProperty("preflightState").GetString(), preflight.State.ToString());

                var step = dossier.Plan.Stages[0].Steps[0];
                var scope = new ActionScope(
                    dossier.Plan.Scope.Project, step.InstanceId, step.ResourceId, step.PatternVersionId);
                Review review = Evaluate(scope, "Apply during the approved window.", Now, null, null);
                Assert.False(review.TimingAndRollbackReady);
                Assert.True(OperationalPlanTimingRollbackHonesty.RecoveryReceiptEstablishedButExecutionNotReady(
                    true, review.TimingAndRollbackReady));
            }

            if (id == "signed-rehearsal-supplies-execution-readiness")
            {
                Dossier dossier = Build();
                var step = dossier.Plan.Stages[0].Steps[0];
                ProjectScopeKey project = dossier.Plan.Scope.Project;
                var scope = new ActionScope(project, step.InstanceId, step.ResourceId, step.PatternVersionId);
                var approved = new ApprovedWindow(scope, Guid.NewGuid(), Now.AddMinutes(-30), Now.AddHours(2));
                var rehearsal = new RollbackReceipt(scope, Guid.NewGuid(), Now.AddMinutes(-10), Now.AddHours(1));
                Review review = Evaluate(scope, "Apply during the approved window.", Now, approved, rehearsal);
                Assert.True(review.TimingAndRollbackReady);
                Assert.False(OperationalPlanTimingRollbackHonesty.RecoveryReceiptEstablishedButExecutionNotReady(
                    dossierRecoveryEstablished, review.TimingAndRollbackReady));
            }
        }
    }

}
