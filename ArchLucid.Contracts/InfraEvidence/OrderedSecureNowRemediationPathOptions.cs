namespace ArchLucid.Contracts.InfraEvidence;

/// <summary>
///     Bounded iteration for simulated SecureNow remediation sequences (TB-2410). Never applies changes to Azure.
/// </summary>
public sealed class OrderedSecureNowRemediationPathOptions
{
    public const int DefaultMaxSteps = 12;

    /// <summary>Maximum greedy cut-point steps to emit.</summary>
    public int MaxSteps { get; init; } = DefaultMaxSteps;

    /// <summary>Stop when remaining ranked paths are at or below this count.</summary>
    public int StopWhenRemainingPathsAtOrBelow { get; init; } = 0;
}