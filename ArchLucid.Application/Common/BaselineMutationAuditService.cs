using ArchLucid.Core.Audit;
using ArchLucid.Core.Diagnostics;
using ArchLucid.Core.Scoping;

using Microsoft.Extensions.Logging;

using ArchLucid.Core.Text;

namespace ArchLucid.Application.Common;

/// <inheritdoc cref = "IBaselineMutationAuditService"/>
public sealed class BaselineMutationAuditService(
    ILogger<BaselineMutationAuditService> logger,
    IAuditService auditService,
    IScopeContextProvider scopeContextProvider) : IBaselineMutationAuditService
{
    private readonly IAuditService _auditService = auditService ?? throw new ArgumentNullException(nameof(auditService));
    private readonly ILogger<BaselineMutationAuditService> _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    private readonly IScopeContextProvider _scopeContextProvider = scopeContextProvider ?? throw new ArgumentNullException(nameof(scopeContextProvider));
    private const int MaxDetailsLength = 500;

    /// <inheritdoc/>
    public async Task RecordAsync(string eventType, string actor, string entityId, string? details = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(eventType);
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(entityId);
        ArgumentException.ThrowIfNullOrWhiteSpace(eventType);
        ArgumentException.ThrowIfNullOrWhiteSpace(actor);
        ArgumentException.ThrowIfNullOrWhiteSpace(entityId);
        string safeDetails = TruncateDetails(details);
        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation("BaselineMutation {EventType} Actor={Actor} EntityId={EntityId} Details={Details}", LogSanitizer.Sanitize(eventType),
                LogSanitizer.Sanitize(actor), LogSanitizer.Sanitize(entityId),
                LogSanitizer.Sanitize(
                    safeDetails)); // codeql[cs/log-forging]: string placeholders sanitized via LogSanitizer; details length-capped in TruncateDetails.
        }

        if (!IsArchitectureBaselineMutationEvent(eventType))
            return;

        string durableDetails = BaselineMutationAuditGovernedArchitectureEventTypes.IsGovernedEcho(eventType)
            ? details?.Trim() ?? string.Empty
            : safeDetails;
        try
        {
            await BaselineMutationAuditArchitectureDurableWriter.TryWriteArchitectureDurableEchoAsync(eventType, actor, entityId, durableDetails, auditService,
                scopeContextProvider, logger, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (DurableAuditWriteFailedException)
        {
            throw;
        }
        catch (Exception ex)
        {
            // Governed Architecture.RunCompleted → Run.CommitCompleted durable echo must fail closed
            // even when the fault is not wrapped as DurableAuditWriteFailedException (ADR 0075 / DR-07).
            if (BaselineMutationAuditGovernedArchitectureEventTypes.IsGovernedEcho(eventType))
            {
                if (logger.IsEnabled(LogLevel.Error))
                {
                    logger.LogError(
                        ex,
                        "Governed baseline durable echo failed closed for {EventType} EntityId={EntityId}",
                        LogSanitizer.Sanitize(eventType),
                        LogSanitizer.Sanitize(entityId));
                }

                throw;
            }

            if (logger.IsEnabled(LogLevel.Warning))
            {
                logger.LogWarning(ex, "Baseline durable echo failed for {EventType} EntityId={EntityId}", LogSanitizer.Sanitize(eventType),
                    LogSanitizer.Sanitize(entityId));
            }
        }
    }

    private static bool IsArchitectureBaselineMutationEvent(string eventType)
    {
        return string.Equals(eventType, AuditEventTypes.Baseline.Architecture.RunFailed, StringComparison.Ordinal) ||
               string.Equals(eventType, AuditEventTypes.Baseline.Architecture.RunCreated, StringComparison.Ordinal) ||
               string.Equals(eventType, AuditEventTypes.Baseline.Architecture.RunStarted, StringComparison.Ordinal) ||
               string.Equals(eventType, AuditEventTypes.Baseline.Architecture.RunExecuteSucceeded, StringComparison.Ordinal) ||
               string.Equals(eventType, AuditEventTypes.Baseline.Architecture.RunCompleted, StringComparison.Ordinal) || string.Equals(eventType,
                   AuditEventTypes.Baseline.Architecture.RunQualityGateRejected, StringComparison.Ordinal);
    }

    private static string TruncateDetails(string? details)
    {
        if (string.IsNullOrEmpty(details))
            return string.Empty;
        string trimmed = details.Trim();
        if (trimmed.Length <= MaxDetailsLength)
            return trimmed;
        return UnicodeTextBoundary.ScalarPrefix(trimmed, MaxDetailsLength) + "…";
    }
}
