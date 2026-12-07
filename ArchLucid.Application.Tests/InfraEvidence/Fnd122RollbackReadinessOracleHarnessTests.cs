using System.Text.Json;

using ArchLucid.Core.Scoping;

using static ArchLucid.Application.InfraEvidence.RemediationInstances.RemediationTimingReadiness;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class Fnd122RollbackReadinessOracleHarnessTests
{
    private const string Plan = "Update the scoped setting during an approved window.";
    private static readonly DateTimeOffset Start = new(2026, 12, 3, 21, 0, 0, TimeSpan.Zero);
    private readonly ActionScope _scope = new(
        ProjectScopeKey.Create(Guid.Parse("11111111-1111-1111-1111-111111111111"),
            Guid.Parse("22222222-2222-2222-2222-222222222222"),
            Guid.Parse("33333333-3333-3333-3333-333333333333")),
        Guid.Parse("44444444-4444-4444-4444-444444444444"),
        Guid.Parse("55555555-5555-5555-5555-555555555555"),
        Guid.Parse("66666666-6666-6666-6666-666666666666"));

    [Fact]
    public void Pinned_evaluator_oracle_cases_match_timing_readiness()
    {
        using JsonDocument document = AssuranceFixtureReader.ReadJson("fnd122", "rollback-readiness-evaluator-cases.json");
        Assert.Equal(1, document.RootElement.GetProperty("schemaVersion").GetInt32());
        DateTimeOffset planningStart = document.RootElement.GetProperty("planningStartUtc").GetDateTimeOffset();
        Assert.Equal(Start, planningStart);

        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (JsonElement caseRow in document.RootElement.GetProperty("cases").EnumerateArray())
        {
            string id = caseRow.GetProperty("id").GetString()!;
            Assert.True(ids.Add(id), $"Duplicate oracle id '{id}'");

            string variant = caseRow.GetProperty("variant").GetString()!;
            JsonElement expect = caseRow.GetProperty("expect");
            bool timingReady = expect.GetProperty("timingAndRollbackReady").GetBoolean();
            string rollback = expect.GetProperty("rollback").GetString()!;
            string window = expect.GetProperty("window").GetString()!;

            var approvedWindow = new ApprovedWindow(_scope, Guid.NewGuid(), Start, Start.AddHours(1));
            DateTimeOffset expires = Start.AddMinutes(30);
            var receipt = new RollbackReceipt(_scope, Guid.NewGuid(), Start.AddMinutes(-2), expires);

            DateTimeOffset at = variant == "at-expiry" ? expires : expires.AddTicks(-1);
            RollbackReceipt? proof = variant switch
            {
                "wrong-target" => receipt with { Scope = _scope with { TargetId = Guid.NewGuid() } },
                "wrong-pattern" => receipt with { Scope = _scope with { PatternVersionId = Guid.NewGuid() } },
                "wrong-project" => receipt with
                {
                    Scope = _scope with
                    {
                        Project = ProjectScopeKey.Create(
                            _scope.Project.TenantId, _scope.Project.WorkspaceId, Guid.NewGuid()),
                    },
                },
                "future-proof" => receipt with { TestedAt = expires.AddHours(1), ExpiresAt = expires.AddHours(2) },
                "missing-proof" => null,
                _ => receipt,
            };

            Review review = Evaluate(_scope, Plan, at, approvedWindow, proof);

            Assert.Equal(Plan, review.Recommendation);
            Assert.Equal(window, review.Window.ToString());
            Assert.Equal(rollback, review.Rollback.ToString());
            Assert.Equal(timingReady, review.TimingAndRollbackReady);
        }
    }
}