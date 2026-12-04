using ArchLucid.Application.InfraEvidence.Temporal;
using ArchLucid.Core.Scoping;

using Microsoft.Extensions.Time.Testing;

using static ArchLucid.Application.InfraEvidence.Temporal.TemporalEvidence;
using static ArchLucid.Application.InfraEvidence.Temporal.TemporalRecollectionRunner;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class TemporalRecollectionRunnerTests
{
    private static readonly DateTimeOffset Start = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly ProjectSnapshotScopeKey Scope = ProjectSnapshotScopeKey.Create(
        ProjectScopeKey.Create(Id(1), Id(2), Id(3)), Id(4));
    private static readonly Requirement A = new(Id(5), "control");
    private static readonly Requirement B = new(Id(6), "resource-version");

    [Fact]
    public async Task Refreshes_only_the_missing_subject_and_does_not_change_the_sealed_input()
    {
        var clock = new FakeTimeProvider(Start);
        Observation[] original = [Row(A, Start.AddSeconds(-1), Start, "sealed-a")];
        var result = await RecollectAsync(Scope, [A, B], original, 2, Start.AddMinutes(1), clock,
            (scope, subject, _) =>
            {
                Assert.Equal(Scope, scope);
                Assert.Equal(B, subject);
                return Task.FromResult(Fresh(clock, subject, "new-b"));
            });
        Assert.Equal(Outcome.Coherent, result.Assessment.Status);
        Assert.Equal(Start.AddMinutes(-1), result.Assessment.CommonFromUtc);
        Assert.Equal(Start.AddMinutes(2), result.Assessment.CommonUntilUtc);
        Assert.Equal(1, result.Attempts);
        Assert.Equal("sealed-a", Assert.Single(original).EvidenceId);
    }

    [Theory]
    [InlineData("aba")]
    [InlineData("version-changed")]
    [InlineData("no-journal")]
    [InlineData("stale-response")]
    [InlineData("partial")]
    public async Task Unstable_or_partial_reads_never_resolve_evidence_and_consume_the_budget(string variant)
    {
        var clock = new FakeTimeProvider(Start);
        var calls = new List<Requirement>();
        var result = await RecollectAsync(Scope, [A, B], [], 3, Start.AddMinutes(1), clock,
            (_, subject, _) =>
            {
                calls.Add(subject);
                var fresh = Fresh(clock, subject, "reading-" + calls.Count);
                return Task.FromResult(variant switch
                {
                    "aba" => fresh with { AfterGeneration = 8 },
                    "version-changed" => fresh with { AfterVersion = "v2" },
                    "no-journal" => fresh with { BeforeGeneration = null, AfterGeneration = null },
                    "stale-response" => fresh with { Observation = Row(subject, Start.AddSeconds(-2), Start.AddSeconds(-1), "stale") },
                    _ => fresh with { Observation = fresh.Observation! with { ContinuityVerified = false } },
                });
            });
        Assert.Equal(new[] { A, B, A }, calls);
        Assert.Equal(3, result.Attempts);
        Assert.Equal(Outcome.Unknown, result.Assessment.Status);
        Assert.Null(result.Assessment.CommonFromUtc);
        Assert.Equal("recollection-attempts-exhausted", result.Disposition);
    }

    [Fact]
    public async Task Throttling_stops_without_a_retry_or_freshness_claim()
    {
        var clock = new FakeTimeProvider(Start);
        var result = await RecollectAsync(Scope, [A, B], [], 3, Start.AddMinutes(1), clock,
            (_, _, _) => Task.FromResult(new Refresh(ReadStatus.Throttled, null, null, null, null, null)));
        Assert.Equal("recollection-throttled", result.Disposition);
        Assert.Equal(1, result.Attempts);
        Assert.Equal(Outcome.Unknown, result.Assessment.Status);
    }

    [Fact]
    public async Task Fresh_reads_with_no_common_effective_interval_do_not_converge()
    {
        var clock = new FakeTimeProvider(Start);
        int round = 0;
        var result = await RecollectAsync(Scope, [A, B], [], 3, Start.AddMinutes(1), clock,
            (_, subject, _) =>
            {
                var fresh = Fresh(clock, subject, "fresh-" + ++round);
                var at = clock.GetUtcNow();
                return Task.FromResult(fresh with
                {
                    Observation = fresh.Observation! with { EffectiveFromUtc = at, EffectiveUntilUtc = at.AddMilliseconds(500) },
                });
            });
        Assert.Equal(3, round);
        Assert.Equal("recollection-attempts-exhausted", result.Disposition);
        Assert.Equal(Outcome.Unknown, result.Assessment.Status);
        Assert.Null(result.Assessment.CommonUntilUtc);
    }

    [Fact]
    public async Task Foreign_evidence_cannot_enter_the_candidate_view()
    {
        var clock = new FakeTimeProvider(Start);
        var result = await RecollectAsync(Scope, [A], [], 2, Start.AddMinutes(1), clock,
            (_, _, _) =>
            {
                var fresh = Fresh(clock, A, "foreign");
                return Task.FromResult(fresh with { Observation = fresh.Observation! with
                    { Scope = ProjectSnapshotScopeKey.Create(Scope.Project, Id(7)) } });
            });
        Assert.Equal("recollection-returned-unbound-evidence", result.Disposition);
        Assert.Equal(Outcome.Unknown, result.Assessment.Status);
    }

    [Fact]
    public async Task Deadline_bounds_the_wait_even_when_a_reader_does_not_cooperate()
    {
        var clock = new FakeTimeProvider(Start);
        var unresponsive = new TaskCompletionSource<Refresh>(TaskCreationOptions.RunContinuationsAsynchronously);
        CancellationToken sent = default;
        var pending = RecollectAsync(Scope, [A], [], 2, Start.AddSeconds(2), clock,
            (_, _, token) =>
            {
                sent = token;
                return unresponsive.Task;
            });
        clock.Advance(TimeSpan.FromSeconds(2));
        var result = await pending;
        Assert.True(sent.IsCancellationRequested);
        Assert.Equal("recollection-deadline-expired", result.Disposition);
        Assert.Equal(1, result.Attempts);
        Assert.Equal(Outcome.Unknown, result.Assessment.Status);
    }

    [Fact]
    public async Task Caller_cancellation_propagates_without_attempting_more_reads()
    {
        var clock = new FakeTimeProvider(Start);
        using var caller = new CancellationTokenSource();
        var pending = RecollectAsync(Scope, [A, B], [], 2, Start.AddMinutes(1), clock,
            (_, _, _) =>
            {
                caller.Cancel();
                return new TaskCompletionSource<Refresh>().Task;
            }, caller.Token);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending);
    }

    [Fact]
    public async Task Exact_persisted_hop_reference_can_use_its_storage_bound_without_widening_version_tokens()
    {
        var clock = new FakeTimeProvider(Start);
        string reference = "snapshot:" + new string('a', 503);
        var valid = await RecollectAsync(Scope, [A], [], 1, Start.AddMinutes(1), clock,
            (_, subject, _) => Task.FromResult(Fresh(clock, subject, reference)));
        Assert.Equal(Outcome.Coherent, valid.Assessment.Status);

        var oversized = await RecollectAsync(Scope, [A], [], 1, Start.AddMinutes(1), clock,
            (_, subject, _) => Task.FromResult(Fresh(clock, subject, reference + "a")));
        Assert.Equal(Outcome.Unknown, oversized.Assessment.Status);

        string version = new('v', 257);
        var invalidVersion = await RecollectAsync(Scope, [A], [], 1, Start.AddMinutes(1), clock,
            (_, subject, _) =>
            {
                var fresh = Fresh(clock, subject, reference);
                return Task.FromResult(fresh with
                {
                    BeforeVersion = version, AfterVersion = version,
                    Observation = fresh.Observation! with { ResourceVersion = version },
                });
            });
        Assert.Equal(Outcome.Unknown, invalidVersion.Assessment.Status);
    }

    private static Refresh Fresh(FakeTimeProvider clock, Requirement subject, string evidence)
    {
        DateTimeOffset requested = clock.GetUtcNow();
        clock.Advance(TimeSpan.FromSeconds(1));
        return new(ReadStatus.Observed, Row(subject, requested, clock.GetUtcNow(), evidence), "v1", "v1", 7, 7);
    }

    private static Observation Row(Requirement subject, DateTimeOffset from, DateTimeOffset received, string evidence) =>
        new(Scope, subject, evidence, from, received, received, received, Start.AddMinutes(-1),
            Start.AddMinutes(2), TimeSpan.Zero, "v1", true);

    private static Guid Id(int value) => new(value, 0, 0, new byte[8]);
}
