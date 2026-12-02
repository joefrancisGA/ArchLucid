using ArchLucid.Core.Resilience;
using ArchLucid.Core.Time;

using FluentAssertions;

namespace ArchLucid.Core.Tests.Resilience;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class CircuitBreakerGateAuditCallbackTests
{
    [Fact]
    public void State_transition_audit_callback_that_throws_does_not_prevent_open_transition()
    {
        MutableUtcClock clock = new(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
        CircuitBreakerOptions options = new()
        {
            FailureThreshold = 1,
            DurationOfBreakSeconds = 10
        };
        List<CircuitBreakerAuditEntry> entries = [];
        CircuitBreakerGate gate = new(
            "audit-throw-gate",
            options,
            new DelegateTimeProvider(clock.ToFunc()),
            entry =>
            {
                entries.Add(entry);
                throw new InvalidOperationException("audit sink offline");
            });

        gate.RecordFailure();

        gate.CurrentState.Should().Be("Open");
        entries.Should().ContainSingle().Which.Should().Be(new CircuitBreakerAuditEntry(
            "audit-throw-gate",
            "StateTransition",
            "Closed",
            "Open",
            null,
            new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)));
    }

    private sealed class MutableUtcClock
    {
        private readonly DateTimeOffset _now;

        public MutableUtcClock(DateTimeOffset start)
        {
            _now = start;
        }

        public Func<DateTimeOffset> ToFunc()
        {
            return () => _now;
        }
    }
}
