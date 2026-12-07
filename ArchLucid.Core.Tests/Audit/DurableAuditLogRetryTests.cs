using System.Diagnostics.Metrics;

using ArchLucid.Core.Audit;
using ArchLucid.Core.Diagnostics;
using ArchLucid.Core.Tests.Diagnostics;

using FluentAssertions;
using FluentAssertions.Specialized;

using Microsoft.Extensions.Logging.Abstractions;

namespace ArchLucid.Core.Tests.Audit;

[Collection("ArchLucidInstrumentation")]
[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class DurableAuditLogRetryTests
{
    [Theory]
    [InlineData(1, 50)]
    [InlineData(2, 100)]
    [InlineData(10, 25600)]
    [InlineData(31, 25600)]
    [InlineData(int.MaxValue, 25600)]
    public void Backoff_is_positive_and_bounded(int attempt, int expectedMilliseconds)
    {
        DurableAuditLogRetry.GetBackoffDelay(attempt).Should().Be(TimeSpan.FromMilliseconds(expectedMilliseconds));
    }

    [Fact]
    public async Task TryLogAsync_rejects_non_positive_max_attempts()
    {
        Func<Task> act = () => DurableAuditLogRetry.TryLogAsync(
            _ => Task.CompletedTask,
            NullLogger.Instance,
            "test-op",
            CancellationToken.None,
            0);

        await act.Should().ThrowAsync<ArgumentOutOfRangeException>()
            .WithParameterName("maxAttempts");
    }

    [Fact]
    public async Task LogOrThrowAsync_propagates_cancellation_during_backoff()
    {
        using CancellationTokenSource cts = new();
        int calls = 0;

        Func<Task> act = () => DurableAuditLogRetry.LogOrThrowAsync(
            _ =>
            {
                calls++;
                cts.Cancel();

                throw new InvalidOperationException("transient");
            },
            NullLogger.Instance,
            "test-op",
            cts.Token,
            3);

        await act.Should().ThrowAsync<OperationCanceledException>();
        calls.Should().Be(1);
    }

    [Fact]
    public async Task TryLogAsync_succeeds_on_first_attempt_without_delay()
    {
        int calls = 0;

        await DurableAuditLogRetry.TryLogAsync(
            _ =>
            {
                calls++;

                return Task.CompletedTask;
            },
            NullLogger.Instance,
            "test-op",
            CancellationToken.None);

        calls.Should().Be(1);
    }

    [Fact]
    public async Task TryLogAsync_retries_then_succeeds()
    {
        int calls = 0;

        await DurableAuditLogRetry.TryLogAsync(
            _ =>
            {
                calls++;

                return calls < 2 ? throw new InvalidOperationException("transient") : Task.CompletedTask;
            },
            NullLogger.Instance,
            "test-op",
            CancellationToken.None);

        calls.Should().Be(2);
    }

    [Fact]
    public async Task TryLogAsync_suppresses_after_max_attempts()
    {
        int calls = 0;

        await DurableAuditLogRetry.TryLogAsync(
            _ =>
            {
                calls++;

                throw new InvalidOperationException("fail");
            },
            NullLogger.Instance,
            "test-op",
            CancellationToken.None,
            2);

        calls.Should().Be(2);
    }

    [Fact]
    public async Task TryLogAsync_propagates_operation_canceled_from_write()
    {
        Func<Task> act = () => DurableAuditLogRetry.TryLogAsync(
            _ => throw new OperationCanceledException(),
            NullLogger.Instance,
            "test-op",
            CancellationToken.None);

        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public async Task TryLogAsync_increments_audit_write_failures_total_when_abandoned_with_metric_event_type()
    {
        using AuditWriteFailureCapture capture = AuditWriteFailureCapture.Start();

        await DurableAuditLogRetry.TryLogAsync(
            _ => throw new InvalidOperationException("fail"),
            NullLogger.Instance,
            "test-op",
            CancellationToken.None,
            2,
            "Run.RetryRequested");

        capture.LongMeasures.Should().Contain(m =>
            m.Name == "archlucid_audit_write_failures_total"
            && m.Value == 1
            && m.Tags.Any(t => t.Key == "event_type" && (string?)t.Value == "Run.RetryRequested"));
    }

    [Fact]
    public async Task TryLogAsync_does_not_increment_counter_on_success_when_metric_event_type_set()
    {
        using AuditWriteFailureCapture capture = AuditWriteFailureCapture.Start();

        await DurableAuditLogRetry.TryLogAsync(
            _ => Task.CompletedTask,
            NullLogger.Instance,
            "test-op",
            CancellationToken.None,
            auditEventTypeForMetrics: "Run.RetryRequested");

        capture.LongMeasures.Should().BeEmpty();
    }

    [Fact]
    public async Task TryLogAsync_does_not_increment_counter_when_abandoned_without_metric_event_type()
    {
        using AuditWriteFailureCapture capture = AuditWriteFailureCapture.Start();

        await DurableAuditLogRetry.TryLogAsync(
            _ => throw new InvalidOperationException("fail"),
            NullLogger.Instance,
            "test-op",
            CancellationToken.None,
            2);

        capture.LongMeasures.Should().BeEmpty();
    }

    [Fact]
    public async Task LogOrThrowAsync_succeeds_on_first_attempt_without_delay()
    {
        int calls = 0;

        await DurableAuditLogRetry.LogOrThrowAsync(
            _ =>
            {
                calls++;

                return Task.CompletedTask;
            },
            NullLogger.Instance,
            "test-op",
            CancellationToken.None);

        calls.Should().Be(1);
    }

    [Fact]
    public async Task LogOrThrowAsync_retries_then_succeeds()
    {
        int calls = 0;

        await DurableAuditLogRetry.LogOrThrowAsync(
            _ =>
            {
                calls++;

                return calls < 2 ? throw new InvalidOperationException("transient") : Task.CompletedTask;
            },
            NullLogger.Instance,
            "test-op",
            CancellationToken.None);

        calls.Should().Be(2);
    }

    [Fact]
    public async Task LogOrThrowAsync_throws_DurableAuditWriteFailedException_after_max_attempts()
    {
        int calls = 0;

        Func<Task> act = () => DurableAuditLogRetry.LogOrThrowAsync(
            _ =>
            {
                calls++;

                throw new InvalidOperationException("fail");
            },
            NullLogger.Instance,
            "governance-approve",
            CancellationToken.None,
            2);

        ExceptionAssertions<DurableAuditWriteFailedException> assertion = await act.Should().ThrowAsync<DurableAuditWriteFailedException>();
        assertion.Which.OperationLabel.Should().Be("governance-approve");
        assertion.Which.InnerException.Should().BeOfType<InvalidOperationException>();

        calls.Should().Be(2);
    }

    [Fact]
    public async Task LogOrThrowAsync_increments_audit_write_failures_total_when_abandoned_with_metric_event_type()
    {
        using AuditWriteFailureCapture capture = AuditWriteFailureCapture.Start();

        Func<Task> act = () => DurableAuditLogRetry.LogOrThrowAsync(
            _ => throw new InvalidOperationException("fail"),
            NullLogger.Instance,
            "test-op",
            CancellationToken.None,
            2,
            "Governance.ApprovalApproved");

        await act.Should().ThrowAsync<DurableAuditWriteFailedException>();

        capture.LongMeasures.Should().Contain(m =>
            m.Name == "archlucid_audit_write_failures_total"
            && m.Value == 1
            && m.Tags.Any(t => t.Key == "event_type" && (string?)t.Value == "Governance.ApprovalApproved"));
    }

    [Fact]
    public async Task LogOrThrowAsync_increments_required_audit_write_abandons_total_when_abandoned()
    {
        using AuditWriteFailureCapture capture = AuditWriteFailureCapture.Start();

        Func<Task> act = () => DurableAuditLogRetry.LogOrThrowAsync(
            _ => throw new InvalidOperationException("fail"),
            NullLogger.Instance,
            "test-op",
            CancellationToken.None,
            2,
            AuditEventTypes.GovernanceApprovalApproved);

        await act.Should().ThrowAsync<DurableAuditWriteFailedException>();

        capture.LongMeasures.Should().Contain(m =>
            m.Name == "archlucid_required_audit_write_abandons_total"
            && m.Value == 1
            && m.Tags.Any(t => t.Key == "event_type" && (string?)t.Value == AuditEventTypes.GovernanceApprovalApproved));
    }

    [Fact]
    public async Task TryLogAsync_does_not_increment_required_audit_write_abandons_total()
    {
        using AuditWriteFailureCapture capture = AuditWriteFailureCapture.Start();

        await DurableAuditLogRetry.TryLogAsync(
            _ => throw new InvalidOperationException("fail"),
            NullLogger.Instance,
            "informational-op",
            CancellationToken.None,
            2,
            AuditEventTypes.RunStarted);

        capture.LongMeasures.Should().NotContain(m => m.Name == "archlucid_required_audit_write_abandons_total");
        capture.LongMeasures.Should().Contain(m =>
            m.Name == "archlucid_audit_write_failures_total"
            && m.Tags.Any(t => t.Key == "event_type" && (string?)t.Value == AuditEventTypes.RunStarted));
    }

    private sealed class AuditWriteFailureCapture : IDisposable
    {
        private readonly MeterListener _listener = new();
        private readonly List<LongMeasurementRecord> _longMeasures = [];

        private AuditWriteFailureCapture()
        {
            _listener.InstrumentPublished = OnInstrumentPublished;
            _listener.SetMeasurementEventCallback<long>(OnLong);
            _listener.Start();
        }

        public IReadOnlyList<LongMeasurementRecord> LongMeasures => _longMeasures;

        public void Dispose() => _listener.Dispose();

        public static AuditWriteFailureCapture Start()
        {
            ArchLucidInstrumentationTestSupport.EnsureInitialized();
            return new AuditWriteFailureCapture();
        }

        static private void OnInstrumentPublished(Instrument instrument, MeterListener meterListener)
        {
            if (instrument.Meter.Name != ArchLucidInstrumentationTestSupport.MeterName)
                return;

            if (instrument.Name is "archlucid_audit_write_failures_total"
                or "archlucid_required_audit_write_abandons_total")
                meterListener.EnableMeasurementEvents(instrument);
        }

        private void OnLong(
            Instrument instrument,
            long measurement,
            ReadOnlySpan<KeyValuePair<string, object?>> tags,
            object? state)
        {
            _ = state;
            _longMeasures.Add(new LongMeasurementRecord(instrument.Name, measurement, ToList(tags)));
        }

        private static List<KeyValuePair<string, object?>> ToList(ReadOnlySpan<KeyValuePair<string, object?>> tags)
        {
            List<KeyValuePair<string, object?>> list = [];

            foreach (KeyValuePair<string, object?> t in tags)
                list.Add(t);

            return list;
        }
    }

    private readonly record struct LongMeasurementRecord(
        string Name,
        long Value,
        IReadOnlyList<KeyValuePair<string, object?>> Tags);
}
