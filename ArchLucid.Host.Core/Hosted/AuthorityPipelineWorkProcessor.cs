using ArchLucid.Application;
using ArchLucid.Application.Runs;
using ArchLucid.Application.Runs.Orchestration;
using ArchLucid.Application.Runs.Orchestration.Pipeline;
using ArchLucid.Core.Diagnostics;
using ArchLucid.Core.Runs;
using ArchLucid.Core.Scoping;
using ArchLucid.Host.Core.Configuration;
using ArchLucid.Host.Core.Coordination;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Orchestration;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace ArchLucid.Host.Core.Hosted;

/// <inheritdoc cref="IAuthorityPipelineWorkProcessor" />
/// <remarks>
///     When hosted in <c>ArchLucid.Worker</c>, Information-level <c>Agent execution state transition</c> logs cover the
///     deferred authority outbox path (run id, states, task ids, outbox id).
/// </remarks>
public sealed class AuthorityPipelineWorkProcessor(
    IServiceScopeFactory scopeFactory,
    IOptions<AuthorityPipelineWorkProcessorOptions> processorOptions,
    TimeProvider timeProvider,
    ILogger<AuthorityPipelineWorkProcessor> logger)
    : RecoverableOutboxProcessorBase<
            AuthorityPipelineWorkOutboxEntry,
            IAuthorityPipelineWorkRepository,
            AuthorityPipelineWorkProcessorOptions>(
        scopeFactory,
        processorOptions,
        timeProvider,
        logger),
        IAuthorityPipelineWorkProcessor
{
    protected override int GetMaxConcurrentBatchEntries(AuthorityPipelineWorkProcessorOptions opts) =>
        opts.MaxConcurrentBatchEntries;

    protected override void LogProcessingFailure(Exception fault, AuthorityPipelineWorkOutboxEntry entry)
    {
        if (Logger.IsEnabled(LogLevel.Warning))
        {
            Logger.LogWarning(
                fault,
                "Authority pipeline work failed for outbox {OutboxId}, run {RunId}.",
                LogSanitizer.Sanitize(entry.OutboxId.ToString()),
                LogSanitizer.Sanitize(entry.RunId.ToString("N")));
        }
    }

    protected override async Task OnDeadLetterAsync(
        IServiceScope scope,
        AuthorityPipelineWorkOutboxEntry entry,
        string summary,
        AuthorityPipelineWorkProcessorOptions opts,
        CancellationToken cancellationToken)
    {
        ScopeContext jobScope = AuthorityPipelineWorkHandlerCore.CreateJobScope(entry);

        if (CommittedRunEvidenceBinding.HasExplicitScope(jobScope) && entry.RunId != Guid.Empty &&
            CommittedRunEvidenceBinding.MatchesDrainScope(jobScope, AmbientScopeContext.CurrentOverride))
        {
            using IDisposable ambient = AuthorityPipelineWorkHandlerCore.PushJobScope(jobScope);
            IRunRepository runRepository = scope.ServiceProvider.GetRequiredService<IRunRepository>();
            await AuthorityPipelineDeadLetterRunMarker.TryMarkRunDeadLetteredAsync(
                runRepository,
                jobScope,
                entry.RunId,
                summary,
                TimeProvider.UtcNowDateTime(),
                cancellationToken,
                scope.ServiceProvider.GetRequiredService<IAuthorityPipelineWorkRepository>()).ConfigureAwait(false);
        }

        if (Logger.IsEnabled(LogLevel.Error))
        {
            Logger.LogError(
                "Authority pipeline work dead-lettered outbox {OutboxId}, run {RunId}, after exhausting retries ({Max}). Summary={Summary}",
                LogSanitizer.Sanitize(entry.OutboxId.ToString()),
                LogSanitizer.Sanitize(entry.RunId.ToString("N")),
                opts.MaxAttemptsBeforeDeadLetter,
                LogSanitizer.Sanitize(summary));
        }
    }

    protected override async Task ProcessEntryAsync(
        IServiceScope scope,
        IAuthorityPipelineWorkRepository workOutbox,
        AuthorityPipelineWorkOutboxEntry entry,
        AuthorityPipelineWorkProcessorOptions opts,
        CancellationToken cancellationToken)
    {
        ScopeContext jobScope = AuthorityPipelineWorkHandlerCore.CreateJobScope(entry);

        if (!CommittedRunEvidenceBinding.MatchesDrainScope(jobScope, AmbientScopeContext.CurrentOverride))
        {
            // Do not consume or retry a different scope's work. Its existing claim can expire.
            Logger.LogWarning("Authority pipeline outbox {OutboxId} is outside the active drain scope; skipping this claim.",
                entry.OutboxId);
            return;
        }

        if (!CommittedRunEvidenceBinding.HasExplicitScope(jobScope) || entry.RunId == Guid.Empty)
        {
            Logger.LogError("Authority pipeline outbox {OutboxId} has an incomplete scope or run ID; marking processed.",
                entry.OutboxId);
            await workOutbox.MarkProcessedAsync(entry.OutboxId, cancellationToken).ConfigureAwait(false);
            return;
        }

        if (!AuthorityPipelineWorkPayloadJson.TryDeserialize(entry.PayloadJson, out AuthorityPipelineWorkPayload? payload) ||
            payload is null ||
            !payload.IsValidForProcessing())
        {
            Logger.LogError(
                "Authority pipeline work outbox {OutboxId} has invalid payload; marking processed.",
                LogSanitizer.Sanitize(entry.OutboxId.ToString()));
            await AcknowledgeAsync(workOutbox, entry, cancellationToken).ConfigureAwait(false);

            return;
        }

        using IDisposable ambient = AuthorityPipelineWorkHandlerCore.PushJobScope(jobScope);

        IRunRepository runRepository = scope.ServiceProvider.GetRequiredService<IRunRepository>();
        RunRecord? persistedRun = await AuthorityPipelineWorkHandlerCore
            .FindBoundActiveRunAsync(runRepository, jobScope, entry.RunId, cancellationToken)
            .ConfigureAwait(false);

        if (persistedRun is null)
        {
            Logger.LogError(
                "Authority pipeline work outbox {OutboxId} has no matching active run {RunId}; marking processed.",
                LogSanitizer.Sanitize(entry.OutboxId.ToString()),
                LogSanitizer.Sanitize(entry.RunId.ToString("N")));
            await AcknowledgeAsync(workOutbox, entry, cancellationToken).ConfigureAwait(false);

            return;
        }

        if (entry.ManualRetryGeneration is null && persistedRun.RetryCount > 0 &&
            await workOutbox.HasBoundManualRetryOperationAsync(ProjectScopeKey.From(jobScope), entry.RunId,
                persistedRun.RetryCount, cancellationToken).ConfigureAwait(false))
            return; // This was a legacy lease for the same delivery before it was reopened.

        IEvidenceBundleRepository bundles = scope.ServiceProvider.GetRequiredService<IEvidenceBundleRepository>();

        if (!await bundles.IsBoundToRunAsync(jobScope, entry.RunId, payload.EvidenceBundleId.Trim(), cancellationToken)
                .ConfigureAwait(false))
        {
            // Detached create can commit the queue row before the bundle is persisted. Use the
            // existing bounded retry path instead of consuming potentially recoverable work.
            throw new InvalidOperationException("Deferred authority evidence bundle is not bound to this run.");
        }

        IAuthorityPipelineWorkHandler handler = ResolveHandler(scope, payload);
        await handler.HandleAsync(entry, payload, cancellationToken).ConfigureAwait(false);
        await AcknowledgeAsync(workOutbox, entry, cancellationToken).ConfigureAwait(false);
    }

    protected override async Task OnProcessingFailedAsync(IServiceScope scope, IAuthorityPipelineWorkRepository outbox,
        AuthorityPipelineWorkOutboxEntry entry, Exception fault, AuthorityPipelineWorkProcessorOptions opts,
        CancellationToken cancellationToken)
    {
        if (fault is AuthorityManualRetryStoppedException)
        {
            if (entry.ManualRetryGeneration is not null)
                await AcknowledgeAsync(outbox, entry, cancellationToken).ConfigureAwait(false);
            return;
        }

        if (entry.ManualRetryGeneration is null)
        {
            await base.OnProcessingFailedAsync(scope, outbox, entry, fault, opts, cancellationToken).ConfigureAwait(false);
            return;
        }

        LogProcessingFailure(fault, entry);
        bool terminal = fault is ConflictException || OutboxProcessorRetryCalculator.RetriesExhaustedAfterThisFailure(
            entry.AttemptCount, opts.MaxAttemptsBeforeDeadLetter);
        DateTime? next = terminal ? null : TimeProvider.UtcNowDateTime()
            .Add(OutboxProcessorRetryCalculator.RetryDelayAfterFailure(entry.AttemptCount, opts));
        string summary = AuthorityPipelineWorkErrorSummary.From(fault);
        string? terminalReason = terminal ? AuthorityPipelineDeadLetterRunMarker.BuildFailureReasonJson(summary) : null;
        bool recorded = await outbox.FinishManualRetryDeliveryAsync(entry, next, summary, cancellationToken, terminalReason)
            .ConfigureAwait(false);
        if (recorded && terminal)
        {
            ScopeContext jobScope = AuthorityPipelineWorkHandlerCore.CreateJobScope(entry);
            using IDisposable ambient = AuthorityPipelineWorkHandlerCore.PushJobScope(jobScope);
            IRunRepository runs = scope.ServiceProvider.GetRequiredService<IRunRepository>();
            await runs.EvictCachedRunAsync(jobScope, entry.RunId, CancellationToken.None).ConfigureAwait(false);
        }
    }

    private static async Task AcknowledgeAsync(IAuthorityPipelineWorkRepository outbox, AuthorityPipelineWorkOutboxEntry entry,
        CancellationToken ct)
    {
        if (entry.ManualRetryGeneration is not null)
            await outbox.FinishManualRetryDeliveryAsync(entry, null, null, ct).ConfigureAwait(false);
        else
            await outbox.MarkProcessedAsync(entry.OutboxId, ct).ConfigureAwait(false);
    }

    protected override AuthorityPipelineWorkProcessorOptions VerifyOptions(
        AuthorityPipelineWorkProcessorOptions configured)
    {
        ArgumentNullException.ThrowIfNull(configured);

        (int lease, int maxAttempts, int baseSecs, int maxSecs, int maxConcurrent) =
            OutboxProcessorOptionsVerifier.NormalizeParallelLeaseRetry(
                configured.LeaseDurationSeconds,
                configured.MaxAttemptsBeforeDeadLetter,
                configured.RetryBackoffBaseSeconds,
                configured.RetryBackoffMaxSeconds,
                configured.MaxConcurrentBatchEntries,
                MaxBatchSize,
                minLeaseDurationSeconds: AuthorityPipelineWorkRepositoryCore.MinLeaseDurationSeconds);

        return new AuthorityPipelineWorkProcessorOptions
        {
            LeaseDurationSeconds = lease,
            MaxAttemptsBeforeDeadLetter = maxAttempts,
            RetryBackoffBaseSeconds = baseSecs,
            RetryBackoffMaxSeconds = maxSecs,
            MaxConcurrentBatchEntries = maxConcurrent,
        };
    }

    private static IAuthorityPipelineWorkHandler ResolveHandler(IServiceScope scope, AuthorityPipelineWorkPayload payload)
    {
        IEnumerable<IAuthorityPipelineWorkHandler> handlers =
            scope.ServiceProvider.GetServices<IAuthorityPipelineWorkHandler>();

        IAuthorityPipelineWorkHandler? handler = handlers.FirstOrDefault(h => h.CanHandle(payload));

        if (handler is null)
        {
            throw new InvalidOperationException(
                "No authority pipeline work handler registered for payload (run continuation).");
        }

        return handler;
    }
}
