namespace ArchLucid.Persistence.Orchestration;

/// <summary>Outcome of attempting durable cancellation of the current run generation.</summary>
public enum AuthorityManualRetryCancellation
{
    NotOwned,
    Canceled,
    AlreadyTerminal,
}
