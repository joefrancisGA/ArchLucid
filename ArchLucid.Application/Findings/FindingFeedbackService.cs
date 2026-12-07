using ArchLucid.Application.Common;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Diagnostics;
using ArchLucid.Core.Feedback;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;

using Microsoft.Extensions.Logging;

namespace ArchLucid.Application.Findings;

public interface IFindingFeedbackService
{
    Task RecordAsync(
        ScopeContext scope,
        string actor,
        FindingFeedbackSubmission submission,
        FindingClassification? classification,
        CancellationToken cancellationToken);
}

/// <summary>
///     Co-commits append-only <c>dbo.FindingFeedback</c> rows with Required <see cref="AuditEventTypes.FindingFeedbackRecorded" /> audit (INV-003 / TB-956).
/// </summary>
public sealed class FindingFeedbackService(
    IFindingFeedbackRepository repository,
    IAuditService auditService,
    IArchLucidUnitOfWorkFactory unitOfWorkFactory,
    ILogger<FindingFeedbackService> logger) : IFindingFeedbackService
{
    private readonly IFindingFeedbackRepository _repository =
        repository ?? throw new ArgumentNullException(nameof(repository));

    private readonly IAuditService _auditService =
        auditService ?? throw new ArgumentNullException(nameof(auditService));

    private readonly IArchLucidUnitOfWorkFactory _unitOfWorkFactory =
        unitOfWorkFactory ?? throw new ArgumentNullException(nameof(unitOfWorkFactory));

    private readonly ILogger<FindingFeedbackService> _logger =
        logger ?? throw new ArgumentNullException(nameof(logger));

    public async Task RecordAsync(
        ScopeContext scope,
        string actor,
        FindingFeedbackSubmission submission,
        FindingClassification? classification,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentException.ThrowIfNullOrWhiteSpace(actor);
        ArgumentNullException.ThrowIfNull(submission);

        AuditEvent auditEvent = FindingInstrumentationAuditSupport.CreateFeedbackRecordedAuditEvent(
            scope,
            actor,
            submission.RunId,
            submission.FindingId,
            submission.Score,
            classification,
            submission.Comment);

        string operationLabel = $"FindingFeedbackRecorded:{LogSanitizer.Sanitize(submission.FindingId)}";

        await using IArchLucidUnitOfWork unitOfWork = await _unitOfWorkFactory.CreateAsync(cancellationToken);

        if (unitOfWork.SupportsExternalTransaction)
        {
            try
            {
                await _repository.InsertAsync(
                    submission,
                    cancellationToken,
                    unitOfWork.Connection,
                    unitOfWork.Transaction);

                await DurableAuditLogRetry.LogOrThrowAsync(
                    ct => _auditService.LogAsync(auditEvent, unitOfWork, ct),
                    _logger,
                    operationLabel,
                    cancellationToken,
                    auditEventTypeForMetrics: AuditEventTypes.FindingFeedbackRecorded);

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
                await _repository.InsertAsync(submission, cancellationToken);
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
                auditEventTypeForMetrics: AuditEventTypes.FindingFeedbackRecorded);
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
                "Finding feedback {Operation} rollback failed; propagating the original failure.",
                operationLabel);
        }
    }
}