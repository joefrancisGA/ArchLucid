using ArchLucid.Application.ArchitectureIntelligence;
using ArchLucid.Application.InfraEvidence.EvidenceReconciliation;
using ArchLucid.Contracts.Common;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.InfraEvidence.AnalyticalCapabilities;
using ArchLucid.Core.Scoping;

using Microsoft.Extensions.Time.Testing;

using static ArchLucid.Application.InfraEvidence.EvidenceReconciliation.EvidenceReconciliation;
using static ArchLucid.Core.InfraEvidence.AnalyticalCapabilities.AnalyticalCapability;
using Reason = ArchLucid.Application.InfraEvidence.EvidenceReconciliation.EvidenceReconciliation.Reason;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class ScopedEvidenceReconciliationTests
{
    private static DateTimeOffset Now => new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);
    private static ScopeFixture Create() => new(new FakeTimeProvider(Now));

    [Fact]
    public async Task Declared_precedence_can_refute_a_same_version_claim_without_discarding_the_opposition()
    {
        var f = Create();
        var answer = await f.Service.ReconcileAsync(new(f.Query, Mode.Historical, "true"),
            [f.Observe("secondary", "true", "v1"), f.Observe("primary", "false", "v1")]);

        Assert.Equal(Outcome.Refuted, answer.Outcome);
        Assert.Equal("false", answer.SupportedValue);
        Assert.Equal(["primary", "secondary"], answer.Dependencies);
        Assert.Single(answer.Original.Conflicts);
    }

    [Fact]
    public async Task Competing_versions_cannot_be_resolved_by_source_precedence_alone()
    {
        var f = Create();
        var answer = await f.Service.ReconcileAsync(new(f.Query, Mode.Current),
            [f.Observe("primary", "true", "v1"), f.Observe("secondary", "false", "v2")]);

        Assert.Equal(Outcome.Inconclusive, answer.Outcome);
        Assert.Equal(Reason.ConflictingVersions, answer.Reason);
        Assert.Null(answer.SupportedValue);
    }

    [Fact]
    public async Task Verified_change_explains_disagreement_in_disjoint_periods()
    {
        var f = Create();
        var change = f.Change() with { ChangedAt = Now.AddMinutes(-1) };
        var first = f.Observe("primary", "true", "v1", Now.AddMinutes(-2), change.ChangedAt);
        var second = f.Observe("secondary", "false", "v2", change.ChangedAt, Now.AddMinutes(1));
        var answer = await f.Service.ReconcileAsync(new(f.Query, Mode.Historical, Change: change), [first, second]);

        Assert.Equal(Outcome.TimeDependent, answer.Outcome);
        Assert.Equal(Reason.VerifiedConfigurationChange, answer.Reason);
        Assert.Contains("change-receipt", answer.Dependencies);
        Assert.Equal(change, answer.RecordedChange);
        Assert.Equal(["v1", "v2"], answer.Versions.Select(row => row.Version));
        Assert.Null(answer.SupportedValue);
    }

    [Fact]
    public async Task Historical_scope_never_invokes_a_probe_even_when_propagation_is_pending()
    {
        var f = Create();
        var probe = new Probe((_, _) => throw new InvalidOperationException("No live substitution."));

        var result = await f.Service.ReconcileAsync(new(f.Query, Mode.Historical, Change: f.Change()), f.Competing(), probe);

        Assert.Equal(Reason.PropagationPending, result.Reason);
        Assert.Equal(0, probe.Calls);
        Assert.Empty(result.FollowUp);
    }

    [Fact]
    public async Task A_change_from_another_snapshot_cannot_enable_reobservation()
    {
        var f = Create();
        var change = f.Change();
        var wrong = change with
        {
            Binding = change.Binding with
            {
                Scope = ProjectSnapshotScopeKey.Create(change.Binding.Scope.Project, Guid.NewGuid()),
            },
        };
        var probe = new Probe((_, _) => throw new InvalidOperationException("Out-of-scope trigger."));

        var result = await f.Service.ReconcileAsync(new(f.Query, Mode.Current, Change: wrong), f.Competing(), probe);

        Assert.Equal(Reason.ConflictingVersions, result.Reason);
        Assert.Equal(0, probe.Calls);
        Assert.Null(result.RecordedChange);
        Assert.DoesNotContain("change-receipt", result.Dependencies);
    }

    [Fact]
    public async Task Old_as_of_cannot_invoke_a_probe_even_if_marked_current()
    {
        var f = Create();
        f.Clock.Advance(TimeSpan.FromMinutes(1));
        var probe = new Probe((_, _) => throw new InvalidOperationException("No historical substitution."));

        var result = await f.Service.ReconcileAsync(new(f.Query, Mode.Current, Change: f.Change()), f.Competing(), probe);

        Assert.Equal(Reason.PropagationPending, result.Reason);
        Assert.Equal(0, probe.Calls);
    }

    [Fact]
    public async Task Unverified_capability_cannot_initiate_reobservation()
    {
        var f = Create();
        var probe = new Probe((_, _) => throw new InvalidOperationException("Capability not established."));
        var query = f.Query with { CapabilityEvidence = null };

        var result = await f.Service.ReconcileAsync(new(query, Mode.Current, Change: f.Change()), f.Competing(), probe);

        Assert.Equal(Outcome.NotTestable, result.Outcome);
        Assert.Equal(EvidenceAuthority.Reason.CapabilityUnverified, result.AuthorityReason);
        Assert.Equal(0, probe.Calls);
    }

    [Fact]
    public async Task Current_permission_denial_stops_after_one_attempt()
    {
        var f = Create();
        var probe = new Probe((_, _) => Task.FromResult(new ProbeRead(ProbeStatus.PermissionDenied, [])));

        var result = await f.Service.ReconcileAsync(new(f.Query, Mode.Current, Change: f.Change()), f.Competing(), probe);

        Assert.Equal(Outcome.NotTestable, result.Outcome);
        Assert.Equal(Reason.PermissionDenied, result.Reason);
        Assert.Equal(1, result.ProbeAttempts);
    }

    [Fact]
    public async Task Permission_denied_competing_receipt_is_not_a_negative_observation()
    {
        var f = Create();
        var row = f.Observe("primary", "false", "v1");
        var answer = await f.Service.ReconcileAsync(new(f.Query, Mode.Historical),
            [row with { Assertion = row.Assertion with { CollectionPermissionVerified = false } }]);

        Assert.Equal(Outcome.NotTestable, answer.Outcome);
        Assert.Equal(Reason.PermissionDenied, answer.Reason);
        Assert.Null(answer.SupportedValue);
    }

    [Fact]
    public async Task Stable_new_version_after_propagation_can_resolve_current_state_only()
    {
        var f = Create();
        var probe = new Probe((request, _) =>
        {
            var at = request.Authority.AsOf;
            return Task.FromResult(new ProbeRead(ProbeStatus.Observed,
                [f.Observe("primary", "false", "v2", at, at.AddMinutes(1))]));
        });

        var task = f.Service.ReconcileAsync(new(f.Query, Mode.Current, "true",
            f.Change() with { ChangedAt = Now.AddSeconds(-29) }), f.Competing(), probe);
        var result = await AdvanceUntilDone(f.Clock, task);

        Assert.Equal(Outcome.Refuted, result.Outcome);
        Assert.Equal("false", result.SupportedValue);
        Assert.True(result.AsOf > Now);
        Assert.Single(result.Original.Conflicts);
        Assert.NotEmpty(result.FollowUp);
    }

    [Fact]
    public async Task Transient_delay_is_bounded_by_attempts_and_preserves_inconclusive_state()
    {
        var f = Create();
        var probe = new Probe((_, _) => Task.FromResult(new ProbeRead(ProbeStatus.RetryLater, [])));

        var result = await AdvanceUntilDone(f.Clock,
            f.Service.ReconcileAsync(new(f.Query, Mode.Current, Change: f.Change()), f.Competing(), probe));

        Assert.Equal(Outcome.Inconclusive, result.Outcome);
        Assert.Equal(Reason.RetryBudgetExhausted, result.Reason);
        Assert.Equal(3, result.ProbeAttempts);
    }

    [Fact]
    public async Task Uncooperative_read_is_bounded_by_clock_budget()
    {
        var f = Create();
        var pending = new TaskCompletionSource<ProbeRead>(TaskCreationOptions.RunContinuationsAsynchronously);
        var probe = new Probe((_, _) => pending.Task);
        var task = f.Service.ReconcileAsync(new(f.Query, Mode.Current, Change: f.Change()), f.Competing(), probe);
        f.Clock.Advance(TimeSpan.FromSeconds(8));

        var result = await task.WaitAsync(TimeSpan.FromSeconds(3));

        Assert.Equal(Reason.RetryBudgetExhausted, result.Reason);
        Assert.Equal(1, result.ProbeAttempts);
    }

    [Fact]
    public async Task Caller_cancellation_is_not_reclassified_as_budget_exhaustion()
    {
        var f = Create();
        using var stop = new CancellationTokenSource();
        var probe = new Probe((_, token) => Task.Delay(Timeout.InfiniteTimeSpan, token)
            .ContinueWith(_ => new ProbeRead(ProbeStatus.Unavailable, []), token));
        var task = f.Service.ReconcileAsync(new(f.Query, Mode.Current, Change: f.Change()), f.Competing(), probe, stop.Token);

        stop.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task);
    }

    private static async Task<Result> AdvanceUntilDone(FakeTimeProvider clock, Task<Result> task)
    {
        for (int tick = 0; tick < 8 && !task.IsCompleted; tick++)
        {
            clock.Advance(TimeSpan.FromSeconds(1));
            await Task.WhenAny(task, Task.Delay(20));
        }

        return await task.WaitAsync(TimeSpan.FromSeconds(3));
    }

    private sealed class Probe(Func<Request, CancellationToken, Task<ProbeRead>> read) : IReadOnlyEvidenceReconciliationProbe
    {
        public int Calls { get; private set; }

        public Task<ProbeRead> ReadAsync(Request request, CancellationToken cancellationToken)
        {
            Calls++;
            return read(request, cancellationToken);
        }
    }

    private sealed class ScopeFixture
    {
        private readonly EvidenceSchema schema = new("inventory", 1);
        private readonly EvidenceAuthority.Claim claim = new(CloudProvider.Azure, "Microsoft.Storage/storageAccounts",
            "AllowBlobPublicAccess", EvidenceAuthority.AssertionState.Observed, EvidenceAuthority.EvidencePlane.ControlPlane);

        public FakeTimeProvider Clock { get; }
        public ScopedEvidenceReconciler Service { get; }
        public EvidenceAuthority.Query Query { get; }

        public ScopeFixture(FakeTimeProvider clock)
        {
            Clock = clock;
            var binding = new ResourceAnalysisCoverage.Binding(
                ProjectSnapshotScopeKey.Create(ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()), Guid.NewGuid()),
                new string('d', 64));
            var release = new EngineRelease(new(Product.ArchLucid, "inventory"), 1);
            var deployment = new Deployment(release, Guid.NewGuid());
            var registry = new AnalyticalCapabilityRegistry(
                [new(deployment, new(ContractVersion, release, schema,
                    [new(CloudProvider.Azure, claim.ResourceType, "configuration", [claim.Property], [new(["captured"])], [])]))]);
            var sourcePolicy = new EvidenceAuthorityRegistry(registry, 1,
                new[] { "primary", "secondary" }.Select((string source, int index) =>
                    new EvidenceAuthority.SourceRule(claim, source, schema, ProvenanceKind.ObservedFact, index + 1,
                        Now.AddDays(-1), null, TimeSpan.FromHours(1))));
            var resource = Guid.NewGuid();
            Query = new(1, binding, resource, claim, Now,
                new(release, claim.Provider, claim.ResourceType, "configuration", schema, deployment.ModuleBuildId),
                new(binding, resource, new(new Dictionary<string, bool>(), new Dictionary<string, bool> { ["captured"] = true })));
            Service = new(new EvidenceValidationPipeline(), sourcePolicy, clock);
        }

        public VerifiedChange Change() => new(Query.AuthorizedBinding, Query.CloudResourceId, claim, "v1", "v2",
            Now.AddSeconds(-10), "change-receipt", true);

        public VersionedAssertion[] Competing() =>
            [Observe("primary", "true", "v1"), Observe("secondary", "false", "v2")];

        public VersionedAssertion Observe(string source, string value, string version,
            DateTimeOffset? start = null, DateTimeOffset? end = null) =>
            new(new(Query.AuthorizedBinding, Query.CloudResourceId, "scoped-original", claim, source, schema,
                ProvenanceKind.ObservedFact, source, [], new(ScopedEvidenceAssertions.ValueKind.Boolean, value),
                true, true, EvidenceStatus.Complete, start ?? Now, start ?? Now.AddMinutes(-2), end ?? Now.AddMinutes(1)), version);
    }
}
