using System.Diagnostics;
using System.Text.Json;

using ArchLucid.Application.Common;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Diagnostics;
using ArchLucid.Core.Manifest;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;

using Microsoft.Extensions.Logging;

namespace ArchLucid.Application.Authority;

/// <summary>
///     Appends <see cref="AuditEventTypes.AuthorityCommittedChainPersisted"/> for authority snapshot chain
///     and golden manifest persistence. Prefer <see cref="LogRequiredInUnitOfWorkAsync"/> so the audit row
///     co-commits with the chain when the unit of work supports external transactions.
/// </summary>
public static class AuthorityCommittedChainDurableAudit
{
    /// <summary>
    ///     Fail-closed Required audit for Working career finalize/commit (ADR 0075 / LP-10).
    ///     Prefer the unit-of-work overload when a shared SQL transaction is available.
    /// </summary>
    public static Task LogRequiredAsync(
        IAuditService auditService,
        IScopeContextProvider scopeProvider,
        string actorId,
        string actorDisplayName,
        ILogger logger,
        Guid authorityRunId,
        string projectSlug,
        AuthorityManifestPersistResult chainResult,
        string source,
        bool richFindingsAndGraph,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(auditService);
        ArgumentNullException.ThrowIfNull(scopeProvider);
        ArgumentException.ThrowIfNullOrWhiteSpace(actorId);
        ArgumentException.ThrowIfNullOrWhiteSpace(actorDisplayName);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentException.ThrowIfNullOrWhiteSpace(projectSlug);
        ArgumentNullException.ThrowIfNull(chainResult);
        ArgumentException.ThrowIfNullOrWhiteSpace(source);

        AuditEvent auditEvent = BuildAuditEvent(
            scopeProvider,
            actorId,
            actorDisplayName,
            authorityRunId,
            projectSlug,
            chainResult,
            source,
            richFindingsAndGraph);

        return DurableAuditLogRetry.LogOrThrowAsync(
            ct => auditService.LogAsync(auditEvent, ct),
            logger,
            OperationLabel(source, authorityRunId),
            cancellationToken,
            auditEventTypeForMetrics: AuditEventTypes.AuthorityCommittedChainPersisted);
    }

    /// <summary>
    ///     Fail-closed Required audit enlisted on <paramref name="unitOfWork"/> so chain rows and the
    ///     audit append commit or roll back together. Requires
    ///     <see cref="IArchLucidUnitOfWork.SupportsExternalTransaction"/>; callers without an enlistable
    ///     UoW must use <see cref="LogRequiredAsync"/>.
    /// </summary>
    public static Task LogRequiredInUnitOfWorkAsync(
        IAuditService auditService,
        IScopeContextProvider scopeProvider,
        string actorId,
        string actorDisplayName,
        ILogger logger,
        Guid authorityRunId,
        string projectSlug,
        AuthorityManifestPersistResult chainResult,
        string source,
        bool richFindingsAndGraph,
        IArchLucidUnitOfWork unitOfWork,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(auditService);
        ArgumentNullException.ThrowIfNull(scopeProvider);
        ArgumentException.ThrowIfNullOrWhiteSpace(actorId);
        ArgumentException.ThrowIfNullOrWhiteSpace(actorDisplayName);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentException.ThrowIfNullOrWhiteSpace(projectSlug);
        ArgumentNullException.ThrowIfNull(chainResult);
        ArgumentException.ThrowIfNullOrWhiteSpace(source);
        ArgumentNullException.ThrowIfNull(unitOfWork);

        if (!unitOfWork.SupportsExternalTransaction)
        {
            throw new InvalidOperationException(
                $"{nameof(LogRequiredInUnitOfWorkAsync)} requires a unit of work with {nameof(IArchLucidUnitOfWork.SupportsExternalTransaction)} (got {unitOfWork.GetType().FullName}); use {nameof(LogRequiredAsync)} for non-enlistable scopes.");
        }

        AuditEvent auditEvent = BuildAuditEvent(
            scopeProvider,
            actorId,
            actorDisplayName,
            authorityRunId,
            projectSlug,
            chainResult,
            source,
            richFindingsAndGraph);

        return DurableAuditLogRetry.LogOrThrowAsync(
            ct => auditService.LogAsync(auditEvent, unitOfWork, ct),
            logger,
            OperationLabel(source, authorityRunId),
            cancellationToken,
            auditEventTypeForMetrics: AuditEventTypes.AuthorityCommittedChainPersisted);
    }

    /// <summary>
    ///     Best-effort informational audit for demo seed / Guided sample paths (TB-001).
    /// </summary>
    [InformationalAudit]
    public static async Task TryLogAsync(
        IAuditService auditService,
        IScopeContextProvider scopeProvider,
        IActorContext actorContext,
        ILogger logger,
        Guid authorityRunId,
        string projectSlug,
        AuthorityManifestPersistResult chainResult,
        string source,
        bool richFindingsAndGraph,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(auditService);
        ArgumentNullException.ThrowIfNull(scopeProvider);
        ArgumentNullException.ThrowIfNull(actorContext);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(projectSlug);
        ArgumentNullException.ThrowIfNull(chainResult);
        ArgumentNullException.ThrowIfNull(source);

        try
        {
            string actorId = actorContext.GetActorId();
            string actorDisplayName = actorContext.GetActor();

            // Informational path stays quiet when identity is missing; Required overloads still fail closed.
            if (string.IsNullOrWhiteSpace(actorId) || string.IsNullOrWhiteSpace(actorDisplayName))
                return;

            AuditEvent auditEvent = BuildAuditEvent(
                scopeProvider,
                actorId,
                actorDisplayName,
                authorityRunId,
                projectSlug,
                chainResult,
                source,
                richFindingsAndGraph);

            await auditService.LogAsync(auditEvent, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            if (logger.IsEnabled(LogLevel.Warning))
            {
                logger.LogWarning(
                    ex,
                    "Durable audit for AuthorityCommittedChainPersisted failed for RunId={RunId}",
                    LogSanitizer.Sanitize(authorityRunId.ToString("N")));
            }
        }
    }

    internal static AuthorityManifestPersistResult FromManifestDocument(ManifestDocument manifest) =>
        new(
            manifest.ContextSnapshotId,
            manifest.GraphSnapshotId,
            manifest.FindingsSnapshotId,
            manifest.DecisionTraceId,
            manifest.ManifestId);

    private static string OperationLabel(string source, Guid authorityRunId) =>
        $"AuthorityCommittedChainPersisted:{LogSanitizer.Sanitize(source)}:{authorityRunId:N}";

    private static AuditEvent BuildAuditEvent(
        IScopeContextProvider scopeProvider,
        string actorId,
        string actorDisplayName,
        Guid authorityRunId,
        string projectSlug,
        AuthorityManifestPersistResult chainResult,
        string source,
        bool richFindingsAndGraph)
    {
        ScopeContext scope = scopeProvider.GetCurrentScope();
        string correlationId = Activity.Current?.Id ?? $"{LogSanitizer.Sanitize(source)}:{authorityRunId:N}";
        object payload = new
        {
            source = LogSanitizer.Sanitize(source),
            projectSlug = LogSanitizer.Sanitize(projectSlug),
            richFindingsAndGraph,
            contextSnapshotId = chainResult.ContextSnapshotId,
            graphSnapshotId = chainResult.GraphSnapshotId,
            findingsSnapshotId = chainResult.FindingsSnapshotId,
            decisionTraceId = chainResult.DecisionTraceId,
            manifestId = chainResult.GoldenManifestId
        };
        AuditEvent auditEvent = scope.CreateAuditEvent(
            AuditEventTypes.AuthorityCommittedChainPersisted,
            actorId,
            actorDisplayName,
            JsonSerializer.Serialize(payload));
        // Preserve caller-supplied actor; AuditService enrichment would otherwise overwrite from HTTP claims.
        auditEvent.ExplicitActor = true;
        auditEvent.RunId = authorityRunId;
        auditEvent.ManifestId = chainResult.GoldenManifestId;
        auditEvent.CorrelationId = correlationId;

        return auditEvent;
    }
}
