using ArchLucid.Application.Governance;
using ArchLucid.Application.InfraEvidence;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;

using static ArchLucid.Application.Governance.PostureAlertPreview.Outcome;
using static ArchLucid.Core.InfraEvidence.PostureLedger;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class Fnd129SecureNowPostureReplayTests
{
    private static readonly ProjectScopeKey Scope = ProjectScopeKey.Create(Key(1), Key(2), Key(3));
    private static readonly Guid Subscription = Key(4);
    private static readonly Guid Designation = Key(5);
    private static readonly DateTime Epoch = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly string Projection = new('A', 64);
    private static readonly string OtherProjection = new('B', 64);
    private static readonly PostureAlertPreview.Policy Policy =
        new(Scope, "synthetic-count-v1", Projection, 9, 5, TimeSpan.FromDays(2));

    [Fact]
    public async Task Six_months_of_small_increases_open_exactly_one_episode_and_path_overlap_does_not_add_exposure()
    {
        var replay = new Replay();
        // Hand-specified decisions in distinct assets, not the weighted FND-129 offline score.
        (int Day, int Assets, PostureAlertPreview.Outcome Expected)[] checkpoints =
        [
            (0, 0, NoAction), (30, 1, NoAction), (60, 2, NoAction), (90, 3, NoAction),
            (120, 4, NoAction), (150, 5, WouldNotify), (180, 6, SuppressDuplicate),
        ];
        foreach (var (day, assets, expected) in checkpoints)
        {
            var observation = day == 0 ? replay.Baseline : Capture(day, assets);
            if (day != 0)
                replay.Deliver(observation);
            var (trend, decision) = await replay.At(day);
            Assert.Equal(assets, trend.ExposureCount);
            Assert.Equal(assets, trend.BaselineDelta);
            Assert.Equal(expected, decision.State);
            Assert.Equal(expected == WouldNotify, decision.WouldSendNotification);
            if (expected == WouldNotify)
                replay.RememberOpen(observation);
        }
    }

    [Fact]
    public async Task Replaying_a_material_capture_and_delivering_an_older_capture_do_not_reopen_a_recovered_episode()
    {
        var replay = new Replay();
        var material = Capture(10, 5);
        var recovered = Capture(12, 0);
        replay.Deliver(material);
        Assert.Equal(WouldNotify, (await replay.At(10)).Decision.State);
        replay.RememberOpen(material);
        Assert.Equal("same-pinned-observation", (await replay.At(10)).Decision.Reason);

        replay.Deliver(recovered);
        Assert.Equal(WouldRecover, (await replay.At(12)).Decision.State);
        replay.RememberClosed(recovered);
        replay.Deliver(Capture(11, 6)); // Delivered late, but effective before verified recovery.
        var (trend, decision) = await replay.At(13);
        Assert.Equal(recovered.CaptureId, trend.LatestCapture);
        Assert.Equal(0, trend.ExposureCount);
        Assert.Equal(SuppressDuplicate, decision.State);
        Assert.False(decision.WouldSendNotification);
    }

    [Fact]
    public async Task Missing_partial_and_model_changed_evidence_do_not_recover_an_open_episode()
    {
        var replay = new Replay();
        var material = Capture(10, 5);
        replay.Deliver(material);
        Assert.Equal(WouldNotify, (await replay.At(10)).Decision.State);
        replay.RememberOpen(material);

        Assert.Equal(Unknown, (await replay.At(20)).Decision.State);
        replay.Deliver(Capture(21, 0, complete: false));
        var (partial, partialDecision) = await replay.At(21);
        Assert.Null(partial.ExposureCount);
        Assert.Equal(Unknown, partialDecision.State);
        replay.Deliver(Capture(22, 0, projection: OtherProjection));
        var (changed, changedDecision) = await replay.At(22);
        Assert.Equal(SecureNowPostureTrend.Status.Incomparable, changed.State);
        Assert.Equal(Unknown, changedDecision.State);
        replay.Deliver(Capture(23, 0));
        Assert.Equal(WouldRecover, (await replay.At(23)).Decision.State);
    }

    [Fact]
    public async Task A_full_history_page_is_not_proof_that_the_trajectory_is_complete()
    {
        var replay = new Replay();
        var material = Capture(200, 5);
        for (int i = 0; i < MaxObservations - 1; i++)
        {
            replay.Deliver(material with
            {
                CaptureId = Key(2000 + i), EffectiveUtc = material.EffectiveUtc.AddMinutes(-i),
            });
        }
        Assert.Equal(WouldNotify, (await replay.At(200)).Decision.State);
        replay.Deliver(material with
        {
            CaptureId = Key(2000 + MaxObservations), EffectiveUtc = material.EffectiveUtc.AddMinutes(-MaxObservations),
        });
        var (trend, decision) = await replay.At(200);
        Assert.Null(trend.ExposureCount);
        Assert.Equal(Unknown, decision.State);
        Assert.Equal("observation_history_unbounded_or_foreign", decision.Reason);
    }

    private static Guid Key(int value) => new(value, 0, 0, new byte[8]);

    private static Observation Capture(int day, int assets, bool complete = true, string? projection = null)
    {
        var rows = new List<Exposure>();
        for (int asset = 1; asset <= assets; asset++)
            rows.Add(new(Key(100 + asset), [Key(200 + asset)]));
        if (assets > 0)
            rows.Add(new(Key(101), [Key(300)])); // An independent second path to the first asset.
        return Freeze(new(Key(1000 + day), Subscription, Epoch.AddDays(day), projection ?? Projection,
            new string('E', 64), complete, rows.ToArray()));
    }

    private sealed class Replay : IPostureObservationLedger, IScopeContextProvider
    {
        private readonly List<Observation> observations = [Capture(0, 0)];
        private PostureAlertPreview.Episode? previous;
        internal Observation Baseline => observations[0];

        internal void Deliver(Observation observation) => observations.Add(observation);

        internal async Task<(SecureNowPostureTrend.Result Trend, PostureAlertPreview.Decision Decision)> At(int day)
        {
            DateTime now = Epoch.AddDays(day);
            var assessment = await new SecureNowPostureTrend(this, this).ReadScopedAsync(
                Subscription, Designation, now, TimeSpan.FromDays(120), TimeSpan.FromDays(4), default);
            return (assessment.Trend, SecureNowPostureAlertHandoff.Evaluate(assessment, Policy, previous, new(now)));
        }

        internal void RememberOpen(Observation observation) => Remember(observation, open: true);

        internal void RememberClosed(Observation observation) => Remember(observation, open: false);

        private void Remember(Observation observation, bool open) =>
            previous = new(Scope, SecureNowPostureAlertHandoff.Subject(Subscription, Designation),
                Policy.Revision, observation.CaptureId, new(observation.EffectiveUtc), open, CriticalAlreadyNotified: false);

        public ScopeContext GetCurrentScope() => new()
        {
            TenantId = Scope.TenantId, WorkspaceId = Scope.WorkspaceId, ProjectId = Scope.ProjectId,
        };

        public Task<Accepted?> ReadAcceptanceAsync(ProjectScopeKey scope, Guid subscriptionId, Guid designationId,
            CancellationToken ct)
        {
            Assert.Equal(Scope, scope);
            Assert.Equal(Subscription, subscriptionId);
            Assert.Equal(Designation, designationId);
            return Task.FromResult<Accepted?>(new(Designation, Epoch, Baseline));
        }

        public Task<IReadOnlyList<Observation>> ListAsync(ProjectScopeKey scope, Guid subscriptionId, DateTime fromUtc,
            DateTime throughUtc, int limit, CancellationToken ct)
        {
            Assert.Equal(Scope, scope);
            Assert.Equal(Subscription, subscriptionId);
            Assert.Equal(MaxObservations, limit);
            return Task.FromResult<IReadOnlyList<Observation>>(observations
                .Where(o => o.EffectiveUtc >= fromUtc && o.EffectiveUtc <= throughUtc)
                .OrderByDescending(o => o.EffectiveUtc).Take(limit).ToArray());
        }

        public Task<WriteResult> AppendAsync(ProjectScopeKey scope, Observation observation, CancellationToken ct) =>
            throw new InvalidOperationException("The replay must not append to the source ledger.");

        public Task<WriteResult> AcceptAsync(ProjectScopeKey scope, Guid designationId, Guid captureId, Guid subscriptionId,
            string projectionSha256, CancellationToken ct) =>
            throw new InvalidOperationException("The replay must not change the accepted baseline.");
    }
}
