using ArchLucid.Application.Findings;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Conversation;
using ArchLucid.Core.Diagnostics;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.Conversation;

using Microsoft.Extensions.Logging;

namespace ArchLucid.Host.Core.Services.Ask;

/// <summary>
///     Co-commits <c>dbo.ConversationMessages</c> assistant rows (and thread touch) with Required
///     <see cref="AuditEventTypes.FindingAskConversationPersisted" /> audit (INV-003 / TB-956).
/// </summary>
public sealed class FindingAskConversationPersistService(
    IConversationMessageRepository messageRepository,
    IConversationThreadRepository threadRepository,
    IAuditService auditService,
    IArchLucidUnitOfWorkFactory unitOfWorkFactory,
    ILogger<FindingAskConversationPersistService> logger) : IFindingAskConversationPersistService
{
    private readonly IConversationMessageRepository _messageRepository =
        messageRepository ?? throw new ArgumentNullException(nameof(messageRepository));

    private readonly IConversationThreadRepository _threadRepository =
        threadRepository ?? throw new ArgumentNullException(nameof(threadRepository));

    private readonly IAuditService _auditService =
        auditService ?? throw new ArgumentNullException(nameof(auditService));

    private readonly IArchLucidUnitOfWorkFactory _unitOfWorkFactory =
        unitOfWorkFactory ?? throw new ArgumentNullException(nameof(unitOfWorkFactory));

    private readonly ILogger<FindingAskConversationPersistService> _logger =
        logger ?? throw new ArgumentNullException(nameof(logger));

    public async Task PersistAssistantTurnWithRequiredAuditAsync(
        ScopeContext scope,
        string actor,
        string findingId,
        Guid runId,
        Guid threadId,
        string answerContent,
        string metadataJson,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentException.ThrowIfNullOrWhiteSpace(actor);
        ArgumentException.ThrowIfNullOrWhiteSpace(findingId);
        ArgumentException.ThrowIfNullOrWhiteSpace(answerContent);
        ArgumentException.ThrowIfNullOrWhiteSpace(metadataJson);

        DateTime createdUtc = TimeProvider.System.UtcNowDateTime();
        ConversationMessage message = new()
        {
            MessageId = Guid.NewGuid(),
            ThreadId = threadId,
            Role = ConversationMessageRole.Assistant,
            Content = answerContent,
            CreatedUtc = createdUtc,
            MetadataJson = metadataJson,
        };

        AuditEvent auditEvent = FindingInstrumentationAuditSupport.CreateAskConversationPersistedAuditEvent(
            scope,
            actor,
            findingId,
            runId,
            threadId);

        string operationLabel = $"FindingAskConversationPersisted:{LogSanitizer.Sanitize(findingId)}";

        await using IArchLucidUnitOfWork unitOfWork = await _unitOfWorkFactory.CreateAsync(cancellationToken);

        if (unitOfWork.SupportsExternalTransaction)
        {
            try
            {
                await _messageRepository.AddAsync(
                    message,
                    cancellationToken,
                    unitOfWork.Connection,
                    unitOfWork.Transaction);

                await _threadRepository.UpdateLastUpdatedAsync(
                    threadId,
                    createdUtc,
                    cancellationToken,
                    unitOfWork.Connection,
                    unitOfWork.Transaction);

                await DurableAuditLogRetry.LogOrThrowAsync(
                    ct => _auditService.LogAsync(auditEvent, unitOfWork, ct),
                    _logger,
                    operationLabel,
                    cancellationToken,
                    auditEventTypeForMetrics: AuditEventTypes.FindingAskConversationPersisted);

                await unitOfWork.CommitAsync(cancellationToken);
            }
            catch
            {
                await TryRollbackAfterFailureAsync(unitOfWork, operationLabel);

                throw;
            }
        }
        else
        {
            try
            {
                await _messageRepository.AddAsync(message, cancellationToken);
                await _threadRepository.UpdateLastUpdatedAsync(threadId, createdUtc, cancellationToken);
                await unitOfWork.CommitAsync(cancellationToken);
            }
            catch
            {
                await TryRollbackAfterFailureAsync(unitOfWork, operationLabel);

                throw;
            }

            await DurableAuditLogRetry.LogOrThrowAsync(
                ct => _auditService.LogAsync(auditEvent, ct),
                _logger,
                operationLabel,
                cancellationToken,
                auditEventTypeForMetrics: AuditEventTypes.FindingAskConversationPersisted);
        }
    }

    private async Task TryRollbackAfterFailureAsync(IArchLucidUnitOfWork unitOfWork, string operationLabel)
    {
        try
        {
            await unitOfWork.RollbackAsync(CancellationToken.None);
        }
        catch (Exception rollbackError)
        {
            _logger.LogWarning(
                rollbackError,
                "Finding ask conversation persist {Operation} rollback failed; propagating the original failure.",
                operationLabel);
        }
    }
}