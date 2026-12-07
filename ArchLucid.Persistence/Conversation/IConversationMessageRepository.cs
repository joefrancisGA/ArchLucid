using System.Data;

using ArchLucid.Core.Conversation;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Persistence.Conversation;

/// <summary>
///     Persistence for <see cref="ConversationMessage" /> rows used by Ask.
/// </summary>
/// <remarks>
///     SQL: <see cref="DapperConversationMessageRepository" />; in-memory:
///     <see cref="InMemoryConversationMessageRepository" />.
///     Primary caller: <c>ArchLucid.Api.Ask.ConversationService</c>.
/// </remarks>
public interface IConversationMessageRepository
{
    /// <summary>Appends a message row.</summary>
    /// <param name="message">Message to persist.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <param name="connection">
    ///     Optional unit-of-work connection; omit together with <paramref name="transaction" /> for owned-connection writes.
    /// </param>
    /// <param name="transaction">
    ///     Optional unit-of-work transaction; must be supplied with <paramref name="connection" /> and belong to that connection.
    /// </param>
    Task AddAsync(
        ConversationMessage message,
        CancellationToken ct,
        IDbConnection? connection = null,
        IDbTransaction? transaction = null);

    /// <summary>Recent immutable proof headers in chronological order, without message bodies or unrelated metadata.</summary>
    Task<IReadOnlyList<ConversationProofRow>> GetRecentProofsAsync(
        ScopeContext scope, Guid threadId, int take, CancellationToken ct);

    /// <summary>Loads only the message IDs authorized by the caller's proof check, in the exact thread and scope.</summary>
    Task<IReadOnlyList<ConversationMessage>> GetAuthorizedMessagesAsync(
        ScopeContext scope, Guid threadId, IReadOnlyCollection<Guid> messageIds, CancellationToken ct);
}
