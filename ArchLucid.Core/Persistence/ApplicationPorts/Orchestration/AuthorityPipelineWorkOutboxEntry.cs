using ArchLucid.Core.Persistence.ApplicationPorts.Coordination;

namespace ArchLucid.Persistence.Orchestration;

/// <summary>One pending row in <c>dbo.AuthorityPipelineWorkOutbox</c>.</summary>
public sealed class AuthorityPipelineWorkOutboxEntry : IRecoverableOutboxEntry
{
    public Guid OutboxId
    {
        get;
        init;
    }

    public Guid RunId
    {
        get;
        init;
    }

    public Guid TenantId
    {
        get;
        init;
    }

    public Guid WorkspaceId
    {
        get;
        init;
    }

    public Guid ProjectId
    {
        get;
        init;
    }

    public string PayloadJson
    {
        get;
        init;
    } = "";

    public DateTime CreatedUtc
    {
        get;
        init;
    }

    /// <summary>Claim / retry bookkeeping stored on <c>dbo.AuthorityPipelineWorkOutbox</c>.</summary>
    public int AttemptCount
    {
        get;
        init;
    }

    public DateTime? LockedUntilUtc
    {
        get;
        init;
    }

    public DateTime? NextAttemptUtc
    {
        get;
        init;
    }

    public string? LastAttemptError
    {
        get;
        init;
    }

    /// <summary>Run retry generation stamped only by an explicit Authority Re-run.</summary>
    public int? ManualRetryGeneration { get; init; }

    public DateTime? DeadLetteredUtc
    {
        get;
        init;
    }
}
