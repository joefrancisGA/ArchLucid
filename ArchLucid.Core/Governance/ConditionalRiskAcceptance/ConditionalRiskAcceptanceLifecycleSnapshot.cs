namespace ArchLucid.Core.Governance.ConditionalRiskAcceptance;

/// <summary>Latest evaluated FND-138 outcome for a scoped risk exception.</summary>
public sealed class ConditionalRiskAcceptanceLifecycleSnapshot
{
    public required Guid RiskExceptionId
    {
        get;
        init;
    }

    public required string FindingId
    {
        get;
        init;
    }

    public required ConditionalRiskAcceptanceLifecycleWireOutcome Outcome
    {
        get;
        init;
    }

    public required bool FindingSuppressed
    {
        get;
        init;
    }

    public required DateTimeOffset EvaluatedAtUtc
    {
        get;
        init;
    }

    public int? ApprovalRevision
    {
        get;
        init;
    }
}