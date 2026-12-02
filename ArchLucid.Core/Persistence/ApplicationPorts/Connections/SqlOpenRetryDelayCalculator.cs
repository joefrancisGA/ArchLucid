namespace ArchLucid.Persistence.Connections;

/// <summary>Computes SQL connection-open retry delays with explicit ±20% jitter bounds.</summary>
public static class SqlOpenRetryDelayCalculator
{
    public const double JitterFraction = 0.20;

    // System timers accept at most this finite delay; uint.MaxValue represents an infinite wait.
    private const double MaximumTimerDelayMilliseconds = uint.MaxValue - 1d;

    public static TimeSpan Calculate(int attemptNumber, TimeSpan baseDelay, int jitterOffsetMilliseconds)
    {
        if (attemptNumber < 1)
            throw new ArgumentOutOfRangeException(nameof(attemptNumber));

        double baseMilliseconds = Math.ScaleB(baseDelay.TotalMilliseconds, attemptNumber - 1);
        double delayMilliseconds = Math.Clamp(
            baseMilliseconds + jitterOffsetMilliseconds,
            0,
            MaximumTimerDelayMilliseconds);

        return TimeSpan.FromMilliseconds(delayMilliseconds);
    }

    public static int ComputeJitterSpanMilliseconds(double baseMilliseconds) =>
        baseMilliseconds > 0
            ? (int)(Math.Min(baseMilliseconds, MaximumTimerDelayMilliseconds) * JitterFraction)
            : 0;
}
