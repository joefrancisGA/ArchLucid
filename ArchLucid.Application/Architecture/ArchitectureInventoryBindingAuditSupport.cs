using System.Text.Json;

using ArchLucid.Core.Audit;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;

using Microsoft.Extensions.Logging;

namespace ArchLucid.Application.Architecture;

/// <summary>
///     Required durable audit for architecture inventory snapshot bind/unbind (AS-055 / ADR 0083 spirit).
/// </summary>
public sealed class ArchitectureInventoryBindingAuditSupport(
    IAuditService auditService,
    ILogger<ArchitectureInventoryBindingAuditSupport> logger)
{
    private readonly IAuditService _auditService =
        auditService ?? throw new ArgumentNullException(nameof(auditService));

    private readonly ILogger<ArchitectureInventoryBindingAuditSupport> _logger =
        logger ?? throw new ArgumentNullException(nameof(logger));

    public Task LogSnapshotBoundAsync(
        ScopeContext scope,
        string actor,
        Guid architectureId,
        Guid snapshotId,
        CancellationToken cancellationToken) =>
        LogRequiredAsync(
            scope,
            actor,
            AuditEventTypes.ArchitectureInventorySnapshotBound,
            architectureId,
            snapshotId,
            unitOfWork: null,
            cancellationToken);

    public Task LogSnapshotBoundInUnitOfWorkAsync(
        ScopeContext scope,
        string actor,
        Guid architectureId,
        Guid snapshotId,
        IArchLucidUnitOfWork unitOfWork,
        CancellationToken cancellationToken) =>
        LogRequiredAsync(
            scope,
            actor,
            AuditEventTypes.ArchitectureInventorySnapshotBound,
            architectureId,
            snapshotId,
            unitOfWork,
            cancellationToken);

    public Task LogSnapshotDetachedAsync(
        ScopeContext scope,
        string actor,
        Guid architectureId,
        CancellationToken cancellationToken) =>
        LogRequiredAsync(
            scope,
            actor,
            AuditEventTypes.ArchitectureInventorySnapshotDetached,
            architectureId,
            snapshotId: null,
            unitOfWork: null,
            cancellationToken);

    public Task LogSnapshotDetachedInUnitOfWorkAsync(
        ScopeContext scope,
        string actor,
        Guid architectureId,
        IArchLucidUnitOfWork unitOfWork,
        CancellationToken cancellationToken) =>
        LogRequiredAsync(
            scope,
            actor,
            AuditEventTypes.ArchitectureInventorySnapshotDetached,
            architectureId,
            snapshotId: null,
            unitOfWork,
            cancellationToken);

    private Task LogRequiredAsync(
        ScopeContext scope,
        string actor,
        string eventType,
        Guid architectureId,
        Guid? snapshotId,
        IArchLucidUnitOfWork? unitOfWork,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentException.ThrowIfNullOrWhiteSpace(actor);
        ArgumentException.ThrowIfNullOrWhiteSpace(eventType);

        string dataJson = snapshotId.HasValue
            ? JsonSerializer.Serialize(new { architectureId, snapshotId })
            : JsonSerializer.Serialize(new { architectureId });

        AuditEvent auditEvent = scope.CreateAuditEvent(eventType, actor, actor, dataJson);

        string operationLabel = snapshotId.HasValue
            ? $"ArchitectureInventorySnapshotBound:{architectureId:N}:{snapshotId:N}"
            : $"ArchitectureInventorySnapshotDetached:{architectureId:N}";

        return DurableAuditLogRetry.LogOrThrowAsync(
            ct => unitOfWork is null
                ? _auditService.LogAsync(auditEvent, ct)
                : _auditService.LogAsync(auditEvent, unitOfWork, ct),
            _logger,
            operationLabel,
            cancellationToken,
            auditEventTypeForMetrics: eventType);
    }
}
