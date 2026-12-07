using ArchLucid.Application.Architecture;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Drafts;
using ArchLucid.Application.Drafts.QuestionSelection;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.Data.Repositories;

using Microsoft.Extensions.Logging;

namespace ArchLucid.Application.Drafts.Stages;

/// <inheritdoc cref="IDraftRequestMutateStage" />
public sealed class DraftRequestMutateStage(
    IDraftRequestRepository draftRepository,
    IQuestionSelectionEngine questionSelectionEngine,
    IWorkspaceSystemNameCollisionGuard workspaceSystemNameCollisionGuard,
    IArchitectureIdentityService architectureIdentityService,
    IPresenterIntakeTrailSyncService presenterIntakeTrailSyncService,
    DraftForceOverwriteAuditSupport draftForceOverwriteAuditSupport,
    IArchLucidUnitOfWorkFactory unitOfWorkFactory,
    ILogger<DraftRequestMutateStage> logger) : IDraftRequestMutateStage
{
    private readonly IDraftRequestRepository _draftRepository =
        draftRepository ?? throw new ArgumentNullException(nameof(draftRepository));

    private readonly IQuestionSelectionEngine _questionSelectionEngine =
        questionSelectionEngine ?? throw new ArgumentNullException(nameof(questionSelectionEngine));

    private readonly IWorkspaceSystemNameCollisionGuard _workspaceSystemNameCollisionGuard =
        workspaceSystemNameCollisionGuard ?? throw new ArgumentNullException(nameof(workspaceSystemNameCollisionGuard));

    private readonly IArchitectureIdentityService _architectureIdentityService =
        architectureIdentityService ?? throw new ArgumentNullException(nameof(architectureIdentityService));

    private readonly IPresenterIntakeTrailSyncService _presenterIntakeTrailSyncService =
        presenterIntakeTrailSyncService ?? throw new ArgumentNullException(nameof(presenterIntakeTrailSyncService));

    private readonly DraftForceOverwriteAuditSupport _draftForceOverwriteAuditSupport =
        draftForceOverwriteAuditSupport ?? throw new ArgumentNullException(nameof(draftForceOverwriteAuditSupport));

    private readonly IArchLucidUnitOfWorkFactory _unitOfWorkFactory =
        unitOfWorkFactory ?? throw new ArgumentNullException(nameof(unitOfWorkFactory));

    private readonly ILogger<DraftRequestMutateStage> _logger =
        logger ?? throw new ArgumentNullException(nameof(logger));

    public async Task<DraftRequestResponse?> PatchAsync(
        ScopeContext scope,
        Guid draftId,
        PatchDraftRequest patch,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(patch);

        DraftRequestResponse? existing = await GetAsync(scope, draftId, cancellationToken);

        if (existing is null)
            return null;

        if (!DraftRequestStateMachine.IsMutable(existing.Status))
            throw new InvalidOperationException($"Draft '{draftId}' is not mutable in status '{existing.Status}'.");

        DraftPatchStaleUpdatedUtcGuard.EnsurePatchNotStaleOrThrow(
            existing,
            patch.ExpectedUpdatedUtc,
            patch.ForceOverwrite == true);

        if (patch.SystemName is not null && !string.IsNullOrWhiteSpace(patch.SystemName))
        {
            string trimmedName = patch.SystemName.Trim();
            string? existingNormalized = WorkspaceSystemNameNormalizer.NormalizeOrNull(existing.Document.SystemName);
            string? proposedNormalized = WorkspaceSystemNameNormalizer.NormalizeOrNull(trimmedName);

            if (proposedNormalized is not null
                && !string.Equals(existingNormalized, proposedNormalized, StringComparison.Ordinal))
            {
                Guid? excludeRunId = ArchitectureReviewSourceRunResolver.TryParseRunGuid(existing.Document.PriorRunId);

                await _workspaceSystemNameCollisionGuard
                    .EnsureAvailableAsync(
                        scope,
                        trimmedName,
                        WorkspaceSystemNameOccupancyKind.Architecture,
                        excludeDraftId: draftId,
                        excludeRunId: excludeRunId,
                        cancellationToken: cancellationToken)
                    .ConfigureAwait(false);
            }
        }

        DateTime previousUpdatedUtc = existing.UpdatedUtc;

        DraftDocumentMutator.ApplyPatch(existing.Document, patch);
        DraftDocumentMutator.SyncTransparencyFromDocument(existing.Document);

        DraftRequestResponse? updated = patch.ForceOverwrite == true
            ? await UpdateForceOverwriteWithRequiredAuditAsync(
                scope,
                draftId,
                existing,
                previousUpdatedUtc,
                cancellationToken)
            : await _draftRepository.UpdateAsync(
                scope.TenantId,
                scope.WorkspaceId,
                scope.ProjectId,
                draftId,
                existing.Status,
                existing.Document,
                existing.RedirectReason,
                existing.SpawnedRunId,
                cancellationToken);

        if (updated is not null)
        {
            await _architectureIdentityService
                .TryUpgradeUntitledDisplayNameFromDraftAsync(scope, draftId, cancellationToken)
                .ConfigureAwait(false);
        }

        return updated;
    }

    public Task<DraftRequestResponse?> AnswerQuestionAsync(
        ScopeContext scope, Guid draftId, AnswerDraftQuestionRequest request, CancellationToken cancellationToken) =>
        AnswerQuestionAsync(scope, draftId, request, authorizedUpdatedUtc: null, cancellationToken);

    public async Task<DraftRequestResponse?> AnswerQuestionAsync(ScopeContext scope, Guid draftId, AnswerDraftQuestionRequest request,
        DateTime? authorizedUpdatedUtc, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.QuestionKey))
            throw new InvalidOperationException("QuestionKey is required.");

        if (string.IsNullOrWhiteSpace(request.Answer))
            throw new InvalidOperationException("Answer is required.");

        DraftRequestResponse? existing = authorizedUpdatedUtc is DateTime revision
            ? await _draftRepository.GetAtAccessRevisionAsync(
                scope.TenantId, scope.WorkspaceId, scope.ProjectId, draftId, revision, cancellationToken)
            : await GetAsync(scope, draftId, cancellationToken);

        if (existing is null)
            return null;

        if (!DraftRequestStateMachine.AllowsPresenterQuestionAnswers(existing.Status, request.PresenterCapture))
            throw new InvalidOperationException(
                $"Draft '{draftId}' does not accept answers in status '{existing.Status}'.");

        string questionKey = request.QuestionKey.Trim();
        string answer = request.Answer.Trim();

        existing.Document.QuestionAnswers[questionKey] = answer;
        DraftDocumentMutator.RemoveSkippedQuestion(existing.Document, questionKey);

        if (request.PresenterCapture)
        {
            string responderLabel = string.IsNullOrWhiteSpace(request.ResponderLabel)
                ? "Room"
                : request.ResponderLabel.Trim();

            DraftDocumentMutator.RecordPresenterAssertedAnswer(
                existing.Document,
                questionKey,
                answer,
                responderLabel,
                TimeProvider.System.GetUtcNow().UtcDateTime);
        }
        else
        {
            DraftDocumentMutator.RecordAssertedAnswer(existing.Document, questionKey, answer);
        }

        DraftRequestResponse? updated = await UpdateQuestionAsync(scope, draftId, existing, authorizedUpdatedUtc, cancellationToken);

        if (updated is not null)
        {
            await _presenterIntakeTrailSyncService
                .TrySyncDraftTransparencyTrailToSpawnedRunAsync(
                    scope,
                    updated.SpawnedRunId,
                    updated.Document.TransparencyTrail,
                    cancellationToken)
                .ConfigureAwait(false);
        }

        return updated;
    }

    public Task<DraftRequestResponse?> SkipQuestionAsync(
        ScopeContext scope, Guid draftId, SkipDraftQuestionRequest request, CancellationToken cancellationToken) =>
        SkipQuestionAsync(scope, draftId, request, authorizedUpdatedUtc: null, cancellationToken);

    public async Task<DraftRequestResponse?> SkipQuestionAsync(ScopeContext scope, Guid draftId, SkipDraftQuestionRequest request,
        DateTime? authorizedUpdatedUtc, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.QuestionKey))
            throw new InvalidOperationException("QuestionKey is required.");

        string questionKey = request.QuestionKey.Trim();

        DraftRequestResponse? existing = authorizedUpdatedUtc is DateTime revision
            ? await _draftRepository.GetAtAccessRevisionAsync(
                scope.TenantId, scope.WorkspaceId, scope.ProjectId, draftId, revision, cancellationToken)
            : await GetAsync(scope, draftId, cancellationToken);

        if (existing is null)
            return null;

        if (!DraftRequestStateMachine.AllowsQuestionAnswers(existing.Status))
            throw new InvalidOperationException(
                $"Draft '{draftId}' does not accept skips in status '{existing.Status}'.");

        QuestionSelectionResult selection = await _questionSelectionEngine.SelectAsync(
            scope.TenantId,
            scope.WorkspaceId,
            scope.ProjectId,
            existing.Document,
            cancellationToken);

        DraftElicitationQuestion? question = selection.AllQuestions
            .FirstOrDefault(candidate =>
                string.Equals(candidate.QuestionKey, questionKey, StringComparison.OrdinalIgnoreCase));

        if (question is null)
            throw new InvalidOperationException($"Question '{questionKey}' is not part of the current selection.");

        existing.Document.QuestionAnswers.Remove(questionKey);
        DraftDocumentMutator.UpsertSkipped(existing.Document, questionKey, question.Tier);

        return await UpdateQuestionAsync(scope, draftId, existing, authorizedUpdatedUtc, cancellationToken);
    }

    private Task<DraftRequestResponse?> UpdateQuestionAsync(
        ScopeContext scope, Guid draftId, DraftRequestResponse existing,
        DateTime? authorizedUpdatedUtc, CancellationToken cancellationToken) =>
        authorizedUpdatedUtc.HasValue
            ? _draftRepository.UpdateAtAccessRevisionAsync(existing, cancellationToken)
            : _draftRepository.UpdateAsync(scope.TenantId, scope.WorkspaceId, scope.ProjectId, draftId,
                existing.Status, existing.Document, existing.RedirectReason, existing.SpawnedRunId, cancellationToken);

    public async Task<DraftRequestResponse?> ReopenAsync(ScopeContext scope, Guid draftId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);

        DraftRequestResponse? existing = await GetAsync(scope, draftId, cancellationToken);

        if (existing is null)
            return null;

        if (!DraftRequestStateMachine.AllowsReopen(existing.Status))
            throw new InvalidOperationException($"Draft '{draftId}' cannot be reopened from status '{existing.Status}'.");

        return await _draftRepository.UpdateAsync(
            scope.TenantId,
            scope.WorkspaceId,
            scope.ProjectId,
            draftId,
            DraftRequestStatus.Drafting,
            existing.Document,
            existing.RedirectReason,
            existing.SpawnedRunId,
            cancellationToken);
    }

    private async Task<DraftRequestResponse?> UpdateForceOverwriteWithRequiredAuditAsync(
        ScopeContext scope,
        Guid draftId,
        DraftRequestResponse existing,
        DateTime previousUpdatedUtc,
        CancellationToken cancellationToken)
    {
        string operationLabel = $"DraftIntakeForceOverwriteApplied:{draftId:N}";
        await using IArchLucidUnitOfWork unitOfWork = await _unitOfWorkFactory.CreateAsync(cancellationToken);

        if (unitOfWork.SupportsExternalTransaction)
        {
            try
            {
                DraftRequestResponse? updated = await _draftRepository.UpdateAsync(
                    scope.TenantId,
                    scope.WorkspaceId,
                    scope.ProjectId,
                    draftId,
                    existing.Status,
                    existing.Document,
                    existing.RedirectReason,
                    existing.SpawnedRunId,
                    cancellationToken,
                    connection: unitOfWork.Connection,
                    transaction: unitOfWork.Transaction,
                    resultSeed: existing);

                if (updated is null)
                {
                    await TryRollbackAfterFailureAsync(unitOfWork, operationLabel);
                    return null;
                }

                await _draftForceOverwriteAuditSupport
                    .LogForceOverwriteInUnitOfWorkAsync(
                        scope,
                        draftId,
                        previousUpdatedUtc,
                        unitOfWork,
                        cancellationToken)
                    .ConfigureAwait(false);

                await unitOfWork.CommitAsync(cancellationToken);
                return updated;
            }
            catch
            {
                await TryRollbackAfterFailureAsync(unitOfWork, operationLabel);
                throw;
            }
        }

        try
        {
            DraftRequestResponse? updated = await _draftRepository.UpdateAsync(
                scope.TenantId,
                scope.WorkspaceId,
                scope.ProjectId,
                draftId,
                existing.Status,
                existing.Document,
                existing.RedirectReason,
                existing.SpawnedRunId,
                cancellationToken,
                resultSeed: existing);

            if (updated is null)
            {
                await TryRollbackAfterFailureAsync(unitOfWork, operationLabel);
                return null;
            }

            await unitOfWork.CommitAsync(cancellationToken);

            // InMemory UoW cannot enlist durable audit; draft row is already committed above.
            // Still fail closed when Required audit cannot be recorded (INV-003).
            await _draftForceOverwriteAuditSupport
                .LogForceOverwriteAsync(scope, draftId, previousUpdatedUtc, cancellationToken)
                .ConfigureAwait(false);

            return updated;
        }
        catch
        {
            await TryRollbackAfterFailureAsync(unitOfWork, operationLabel);
            throw;
        }
    }

    private async Task TryRollbackAfterFailureAsync(IArchLucidUnitOfWork unitOfWork, string operationLabel)
    {
        try
        {
            await unitOfWork.RollbackAsync(CancellationToken.None);
        }
        catch (Exception rollbackEx)
        {
            _logger.LogWarning(
                rollbackEx,
                "Rollback failed after {OperationLabel}; original failure is preserved.",
                operationLabel);
        }
    }

    private Task<DraftRequestResponse?> GetAsync(ScopeContext scope, Guid draftId, CancellationToken cancellationToken) =>
        _draftRepository.GetAsync(scope.TenantId, scope.WorkspaceId, scope.ProjectId, draftId, cancellationToken);
}
