using ArchLucid.Core.Scoping;

namespace ArchLucid.Host.Core.Services.Ask;

/// <summary>
///     Co-commits finding-scoped Ask assistant turns with Required <c>FindingAskConversationPersisted</c> audit (INV-003 / TB-956).
/// </summary>
public interface IFindingAskConversationPersistService
{
    Task PersistAssistantTurnWithRequiredAuditAsync(
        ScopeContext scope,
        string actor,
        string findingId,
        Guid runId,
        Guid threadId,
        string answerContent,
        string metadataJson,
        CancellationToken cancellationToken);
}