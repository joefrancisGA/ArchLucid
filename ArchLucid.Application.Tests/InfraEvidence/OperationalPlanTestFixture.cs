using ArchLucid.Application.InfraEvidence.RemediationPortfolio;
using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Core.Scoping;

using static ArchLucid.Application.InfraEvidence.RemediationPortfolio.OperationalPlanPreflight;

namespace ArchLucid.Application.Tests.InfraEvidence;

/// <summary>Shared offline dossier builders for operational-plan preflight and timing readiness tests.</summary>
internal static class OperationalPlanTestFixture
{
    internal static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    internal static Dossier Build()
    {
        var project = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var snapshot = ProjectSnapshotScopeKey.Create(project, Guid.NewGuid());
        var first = new Step("step-one", Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), []);
        var next = new Step("step-two", Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), ["step-one"]);
        var dependency = new OperationalDependencySnapshot(OperationalDependencySource.AzureInventory, snapshot.SnapshotId, "graph-revision-v1", Now.AddHours(-1).UtcDateTime);
        var plan = new Plan(Guid.NewGuid(), snapshot, "production", "operator:requester", dependency, ["orders"],
            [new("start", new(Now.AddHours(1), Now.AddHours(2)), [first], new(Digest('A'), "independent health checks pass", "order errors exceed budget"),
                new(RecoveryKind.Rollback, Digest('B'), "stage starts harming orders", 600)),
             new("finish", new(Now.AddHours(2), Now.AddHours(3)), [next], new(Digest('A'), "independent health checks pass", "order errors exceed budget"),
                new(RecoveryKind.CompensatingRecovery, Digest('C'), "stage starts harming orders", 900))]);
        var context = new OperationalContinuityContext(new(project.TenantId, project.WorkspaceId, project.ProjectId), dependency,
            "orders", plan.Environment, Now.AddHours(-2), Now.AddHours(-1));
        var policy = OperationalSafetyPolicyRules.Resolve(context.Scope, context.ServiceId,
            new(Guid.NewGuid(), new(MaximumCriticalOutages: 1, RequireRollbackEvidence: true)), null);
        var scenario = new OperationalContinuityScenarioResult([], [new("orders", "Orders", "Critical", "available", "available",
            "unchanged", "known-inventory-evidence")], 0, 0, "no additional critical outage", "restore orders");
        var hash = DescribePlan(plan)!;
        Receipt ReceiptFor(EvidenceKind kind, string? stage = null) =>
            new(kind, stage, snapshot, hash, Digest('E'), Now.AddMinutes(-5), Now.AddMinutes(30), EvidenceState.Established);
        return new(plan, [ReceiptFor(EvidenceKind.Dependencies), ReceiptFor(EvidenceKind.ModeledImpact),
            ReceiptFor(EvidenceKind.OwnerConstraints), ReceiptFor(EvidenceKind.OperatingConditions), ReceiptFor(EvidenceKind.Checkpoint, "start"),
            ReceiptFor(EvidenceKind.Recovery, "start"), ReceiptFor(EvidenceKind.Checkpoint, "finish"), ReceiptFor(EvidenceKind.Recovery, "finish")],
            [new("start", context, policy, scenario, true, new()), new("finish", context, policy, scenario, true, new())]);
    }

    internal static string Digest(char token) => new(token, 64);
}
