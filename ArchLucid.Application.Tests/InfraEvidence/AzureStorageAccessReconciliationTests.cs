using ArchLucid.Application.InfraEvidence.EvidenceReconciliation;
using ArchLucid.Core.InfraEvidence.AnalyticalCapabilities;
using ArchLucid.Core.Scoping;

using static ArchLucid.Application.InfraEvidence.EvidenceReconciliation.AzureStorageAccessReconciler;
using static ArchLucid.Application.InfraEvidence.EvidenceReconciliation.EvidenceReconciliation;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class AzureStorageAccessReconciliationTests
{
    private static DateTimeOffset AsOf => new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Account_setting_without_container_observation_is_not_effective_configuration()
    {
        var subject = MakeSubject();
        var result = Evaluate(subject, AsOf, [Row(subject, ControlKind.AccountAnonymousAccess, ControlState.Allows)]);

        Assert.Equal(Outcome.NotTestable, result.Outcome);
        Assert.Null(result.PermittedByConfiguration);
    }

    [Theory]
    [InlineData(ControlKind.AccountAnonymousAccess)]
    [InlineData(ControlKind.ContainerAnonymousAccess)]
    [InlineData(ControlKind.InheritedEffectivePolicy)]
    [InlineData(ControlKind.EffectiveNetworkControl)]
    public void A_verified_effective_restriction_cannot_be_overridden_by_other_allowing_controls(ControlKind restricting)
    {
        var subject = MakeSubject();
        var rows = AllAllow(subject).Select(row => row.Kind == restricting ? row with { State = ControlState.Restricts } : row).ToArray();
        var result = Evaluate(subject, AsOf, rows, expectedPermittedByConfiguration: true);

        Assert.Equal(Outcome.Refuted, result.Outcome);
        Assert.Equal(Reason.StorageRestriction, result.Reason);
        Assert.False(result.PermittedByConfiguration);
        Assert.Equal(4, result.Evidence.Count);
    }

    [Fact]
    public void Effective_assessment_needs_both_resources_and_every_unresolved_gate()
    {
        var subject = MakeSubject();
        var rows = AllAllow(subject);
        var result = Evaluate(subject, AsOf, rows);

        Assert.Equal(Outcome.Resolved, result.Outcome);
        Assert.True(result.PermittedByConfiguration);

        var missing = Evaluate(subject, AsOf, rows.Where(row => row.Kind != ControlKind.InheritedEffectivePolicy).ToArray());

        Assert.Equal(Outcome.NotTestable, missing.Outcome);
        Assert.Null(missing.PermittedByConfiguration);
    }

    [Fact]
    public void Contradictory_versions_are_not_decided_by_control_input_order()
    {
        var subject = MakeSubject();
        var rows = AllAllow(subject);
        var contradictory = rows[0] with { Version = "v2", State = ControlState.Restricts, EvidenceReference = "second" };

        var result = Evaluate(subject, AsOf, [contradictory, .. rows]);

        Assert.Equal(Outcome.Inconclusive, result.Outcome);
        Assert.Equal(Reason.StorageControlConflict, result.Reason);
        Assert.Null(result.PermittedByConfiguration);
    }

    [Theory]
    [InlineData("expired")]
    [InlineData("permission-denied")]
    [InlineData("another-effective-assessment")]
    [InlineData("different-container")]
    [InlineData("different-snapshot")]
    public void Unverified_or_unbound_control_receipts_do_not_release_the_gate(string fault)
    {
        var subject = MakeSubject();
        var rows = AllAllow(subject);
        var access = rows[1];

        rows[1] = fault switch
        {
            "expired" => access with { AppliesUntil = AsOf },
            "permission-denied" => access with { PermissionVerified = false },
            "another-effective-assessment" => access with { Subject = subject with { EvaluationId = "other" } },
            "different-container" => access with { Subject = subject with { ContainerArmId = subject.ContainerArmId + "-other" } },
            "different-snapshot" => access with { Subject = subject with
            {
                Binding = subject.Binding with { Scope = ProjectSnapshotScopeKey.Create(subject.Binding.Scope.Project, Guid.NewGuid()) },
            } },
            _ => throw new ArgumentOutOfRangeException(nameof(fault)),
        };

        Assert.Null(Evaluate(subject, AsOf, rows).PermittedByConfiguration);
    }

    [Fact]
    public void Static_website_and_mismatched_parent_are_not_reconciled_as_blob_service_controls()
    {
        var subject = MakeSubject();
        Assert.Equal(Reason.UnsupportedEndpoint,
            Evaluate(subject with { Endpoint = Endpoint.StaticWebsite }, AsOf, AllAllow(subject)).Reason);
        Assert.Equal(Reason.InvalidRequest,
            Evaluate(subject with { AccountArmId = subject.AccountArmId + "other" }, AsOf, AllAllow(subject)).Reason);
    }

    private static Subject MakeSubject()
    {
        var scope = ProjectSnapshotScopeKey.Create(ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()), Guid.NewGuid());
        const string account = "/subscriptions/01000000-0000-4000-8000-000000000001/resourceGroups/fg/providers/Microsoft.Storage/storageAccounts/exampleacct";
        return new(new ResourceAnalysisCoverage.Binding(scope, new string('e', 64)), account,
            account + "/blobServices/default/containers/example", Endpoint.BlobService, "evaluated-state");
    }

    private static Control[] AllAllow(Subject subject) =>
    [
        Row(subject, ControlKind.AccountAnonymousAccess, ControlState.Allows),
        Row(subject, ControlKind.ContainerAnonymousAccess, ControlState.Allows),
        Row(subject, ControlKind.InheritedEffectivePolicy, ControlState.NotApplicable),
        Row(subject, ControlKind.EffectiveNetworkControl, ControlState.Allows),
    ];

    private static Control Row(Subject subject, ControlKind kind, ControlState state) =>
        new(subject, kind, state, kind + "-v1", AsOf.AddMinutes(-1), AsOf.AddMinutes(-1), AsOf.AddMinutes(1),
            kind.ToString(), true, true, true);
}
