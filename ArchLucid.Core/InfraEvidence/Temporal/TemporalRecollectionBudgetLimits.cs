namespace ArchLucid.Core.InfraEvidence.Temporal;

/// <summary>Shared bounded-recollection limits for scoped temporal reconciliation.</summary>
public static class TemporalRecollectionBudgetLimits
{
    public const int DefaultAttemptLimit = 3;

    public static readonly TimeSpan DefaultDeadline = TimeSpan.FromMinutes(2);

    public static readonly TimeSpan MaximumDeadline = TimeSpan.FromMinutes(5);
}