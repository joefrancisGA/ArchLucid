using ArchLucid.Application.Governance;
using ArchLucid.Application.InfraEvidence;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;

using static ArchLucid.Core.InfraEvidence.PostureLedger;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class SecureNowPostureAlertHandoffTests
{
    private static readonly ProjectScopeKey Scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
    private static readonly Guid Subscription = Guid.NewGuid();
    private static readonly Guid Designation = Guid.NewGuid();
    private static readonly DateTime Start = new(2026, 11, 27, 12, 0, 0, DateTimeKind.Utc);
    private static readonly string Projection = new('A', 64);
    private static readonly string NewProjection = new('B', 64);
    private static readonly PostureAlertPreview.Policy Policy = new(Scope, "thresholds-v1", Projection, 2, 2, TimeSpan.FromHours(1));

    [Fact]
    public async Task Ledger_threshold_crossing_opens_once_and_only_fresh_complete_evidence_can_recover()
    {
        var material = Observe(10, 2);
        var assessment = await ReadAsync(material);
        var opened = Evaluate(assessment, Policy, null, material.EffectiveUtc);
        Assert.Equal(PostureAlertPreview.Outcome.WouldNotify, opened.State);
        Assert.Equal("materiality-threshold-met", opened.Reason);
        Assert.True(opened.WouldSendNotification);
        var episode = OpenEpisode(material);
        Assert.Equal(PostureAlertPreview.Outcome.SuppressDuplicate,
            Evaluate(assessment, Policy, episode, material.EffectiveUtc).State);

        var below = Observe(11, 0);
        Assert.Equal(PostureAlertPreview.Outcome.WouldRecover,
            Evaluate(await ReadAsync(below), Policy, episode, below.EffectiveUtc).State);
    }

    [Fact]
    public async Task Missing_coverage_keeps_an_open_episode_and_does_not_create_a_zero_count()
    {
        var partial = Observe(11, 0) with { Complete = false };
        var assessment = await ReadAsync(partial);
        Assert.Null(assessment.Trend.ExposureCount);
        Assert.Equal(PostureAlertPreview.Outcome.Unknown,
            Evaluate(assessment, Policy, OpenEpisode(Observe(10, 2)), partial.EffectiveUtc).State);
    }

    [Fact]
    public async Task Changed_projection_is_not_deterioration_even_if_its_new_baseline_is_comparable()
    {
        var changed = Observe(11, 3) with { ProjectionSha256 = NewProjection };
        var incomparable = await ReadAsync(changed);
        Assert.Equal(SecureNowPostureTrend.Status.Incomparable, incomparable.Trend.State);
        Assert.Equal(PostureAlertPreview.Outcome.Unknown, Evaluate(incomparable, Policy, null, changed.EffectiveUtc).State);

        var newBaseline = await ReadAsync(changed, NewProjection);
        Assert.Equal(SecureNowPostureTrend.Status.Known, newBaseline.Trend.State);
        Assert.Equal(PostureAlertPreview.Outcome.Unknown, Evaluate(newBaseline, Policy, null, changed.EffectiveUtc).State);
    }

    [Fact]
    public async Task Ledger_observation_time_and_exact_policy_scope_are_not_replaced_by_request_values()
    {
        var material = Observe(10, 2);
        var later = material.EffectiveUtc.AddHours(1);
        var assessment = await ReadAsync(material, asOf: later);
        var fresh = Evaluate(assessment, Policy, null, material.EffectiveUtc);
        Assert.Equal(PostureAlertPreview.Outcome.WouldNotify, fresh.State);
        Assert.Equal(PostureAlertPreview.Outcome.Unknown, Evaluate(assessment, Policy, null, later).State);

        var foreign = Policy with { Scope = ProjectScopeKey.Create(Guid.NewGuid(), Scope.WorkspaceId, Scope.ProjectId) };
        Assert.Equal(PostureAlertPreview.Outcome.Unknown, Evaluate(assessment, foreign, null, material.EffectiveUtc).State);
        Assert.Equal(PostureAlertPreview.Outcome.Unknown,
            Evaluate(assessment, Policy with { Revision = "thresholds-v2" }, OpenEpisode(material), material.EffectiveUtc).State);
    }

    private static Task<SecureNowPostureTrend.ScopedResult> ReadAsync(Observation latest, string? baselineProjection = null,
        DateTime? asOf = null)
    {
        var original = Observe(0, 0) with { ProjectionSha256 = baselineProjection ?? Projection };
        var ledger = new Ledger(new(Designation, Start, original), latest);
        return new SecureNowPostureTrend(ledger, new ScopeProvider()).ReadScopedAsync(
            Subscription, Designation, asOf ?? latest.EffectiveUtc, TimeSpan.FromHours(12), TimeSpan.FromHours(3), default);
    }

    private static PostureAlertPreview.Decision Evaluate(SecureNowPostureTrend.ScopedResult assessment,
        PostureAlertPreview.Policy policy, PostureAlertPreview.Episode? previous, DateTime now) =>
        SecureNowPostureAlertHandoff.Evaluate(assessment, policy, previous, new DateTimeOffset(now));

    private static PostureAlertPreview.Episode OpenEpisode(Observation observation) =>
        new(Scope, SecureNowPostureAlertHandoff.Subject(Subscription, Designation), Policy.Revision, observation.CaptureId,
            new DateTimeOffset(observation.EffectiveUtc), Open: true, CriticalAlreadyNotified: false);

    private static Observation Observe(int hours, int assets) => Freeze(new(Guid.NewGuid(), Subscription,
        Start.AddHours(hours), Projection, new string('E', 64), true,
        Enumerable.Range(0, assets).Select(_ => new Exposure(Guid.NewGuid(), [Guid.NewGuid()])).ToArray()));

    private sealed class ScopeProvider : IScopeContextProvider
    {
        public ScopeContext GetCurrentScope() => new()
        {
            TenantId = Scope.TenantId, WorkspaceId = Scope.WorkspaceId, ProjectId = Scope.ProjectId,
        };
    }

    private sealed class Ledger(Accepted accepted, Observation latest) : IPostureObservationLedger
    {
        public Task<Accepted?> ReadAcceptanceAsync(ProjectScopeKey scope, Guid subscriptionId, Guid designationId,
            CancellationToken ct)
        {
            Assert.Equal(Scope, scope);
            Assert.Equal(Subscription, subscriptionId);
            Assert.Equal(Designation, designationId);
            return Task.FromResult<Accepted?>(accepted);
        }

        public Task<IReadOnlyList<Observation>> ListAsync(ProjectScopeKey scope, Guid subscriptionId, DateTime fromUtc,
            DateTime throughUtc, int limit, CancellationToken ct)
        {
            Assert.Equal(Scope, scope);
            Assert.Equal(Subscription, subscriptionId);
            Assert.Equal(MaxObservations, limit);
            return Task.FromResult<IReadOnlyList<Observation>>([latest]);
        }

        public Task<WriteResult> AppendAsync(ProjectScopeKey scope, Observation observation, CancellationToken ct) =>
            throw new InvalidOperationException("A preview may not write an observation.");

        public Task<WriteResult> AcceptAsync(ProjectScopeKey scope, Guid designationId, Guid captureId, Guid subscriptionId,
            string projectionSha256, CancellationToken ct) =>
            throw new InvalidOperationException("A preview may not accept a baseline.");
    }
}
