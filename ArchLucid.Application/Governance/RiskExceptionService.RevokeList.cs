using System.Text.Json;

using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.Serialization;

namespace ArchLucid.Application.Governance;

public sealed partial class RiskExceptionService
{
    public Task<RiskExceptionRecord?> GetByIdAsync(
        Guid tenantId,
        Guid riskExceptionId,
        CancellationToken cancellationToken = default)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant id is required.", nameof(tenantId));

        if (riskExceptionId == Guid.Empty)
            throw new ArgumentException("Risk exception id is required.", nameof(riskExceptionId));

        return repository.GetByIdAsync(tenantId, riskExceptionId, cancellationToken);
    }

    public async Task RevokeAsync(
        Guid tenantId,
        Guid riskExceptionId,
        string revokedByUserId,
        CancellationToken cancellationToken = default)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant id is required.", nameof(tenantId));

        if (riskExceptionId == Guid.Empty)
            throw new ArgumentException("Risk exception id is required.", nameof(riskExceptionId));

        if (string.IsNullOrWhiteSpace(revokedByUserId))
            throw new ArgumentException("Revoked-by user id is required.", nameof(revokedByUserId));

        DateTimeOffset now = TimeProvider.System.UtcNowDateTime();

        RiskExceptionRecord? existing = await repository.GetByIdAsync(tenantId, riskExceptionId, cancellationToken);

        if (existing is null)
            throw new InvalidOperationException("Risk exception was not found.");

        await MarkAndAuditExpiredAsync(tenantId, now, cancellationToken);

        existing = await repository.GetByIdAsync(tenantId, riskExceptionId, cancellationToken);

        if (existing is null)
            throw new InvalidOperationException("Risk exception was not found.");

        if (existing.Status == RiskExceptionStatus.Revoked)
            return;

        if (existing.Status != RiskExceptionStatus.Active)
        {
            throw new ConflictException("Only active risk exceptions can be revoked.");
        }

        await repository.RevokeAsync(
            tenantId,
            riskExceptionId,
            revokedByUserId.Trim(),
            now,
            cancellationToken);

        AuditEvent revokedAudit = new()
        {
            EventType = AuditEventTypes.RiskExceptionRevoked,
            ActorUserId = revokedByUserId.Trim(),
            ActorUserName = revokedByUserId.Trim(),
            TenantId = tenantId,
            WorkspaceId = existing.WorkspaceId,
            ProjectId = existing.ProjectId,
            RunId = existing.RunId,
            DataJson = JsonSerializer.Serialize(new { riskExceptionId }, AuditJsonSerializationOptions.Instance),
        };

        await LogRequiredAsync(revokedAudit, $"RiskExceptionRevoked:{riskExceptionId:N}", cancellationToken);
    }

    public async Task<IReadOnlyList<RiskExceptionRecord>> ListActiveAsync(
        Guid tenantId,
        Guid? projectId,
        CancellationToken cancellationToken = default)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant id is required.", nameof(tenantId));

        await MarkAndAuditExpiredAsync(tenantId, TimeProvider.System.UtcNowDateTime(), cancellationToken);

        return await repository.ListActiveForTenantAsync(tenantId, projectId, cancellationToken);
    }

    public async Task<IReadOnlyList<RiskExceptionRecord>> ListRetiredSinceAsync(
        Guid tenantId,
        Guid? projectId,
        DateTimeOffset sinceUtc,
        CancellationToken cancellationToken = default)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant id is required.", nameof(tenantId));

        return await repository.ListRetiredSinceUtcAsync(tenantId, projectId, sinceUtc, cancellationToken);
    }

    private async Task MarkAndAuditExpiredAsync(
        Guid tenantId,
        DateTimeOffset asOfUtc,
        CancellationToken cancellationToken)
    {
        await using IArchLucidUnitOfWork unitOfWork = await unitOfWorkFactory.CreateAsync(cancellationToken);

        if (unitOfWork.SupportsExternalTransaction)
        {
            try
            {
                IReadOnlyList<RiskExceptionRecord> expired = await repository.MarkExpiredAsync(
                    tenantId,
                    asOfUtc,
                    cancellationToken,
                    unitOfWork.Connection,
                    unitOfWork.Transaction);

                await AuditExpiredAsync(expired, unitOfWork, cancellationToken);
                await unitOfWork.CommitAsync(cancellationToken);
            }
            catch
            {
                await unitOfWork.RollbackAsync(cancellationToken);
                throw;
            }

            return;
        }

        try
        {
            IReadOnlyList<RiskExceptionRecord> expired =
                await repository.MarkExpiredAsync(tenantId, asOfUtc, cancellationToken);
            await unitOfWork.CommitAsync(cancellationToken);

            // InMemory UoW cannot enlist durable audit; expire flips already committed above.
            // Still fail closed to the caller when Required audit cannot be recorded (INV-003).
            await AuditExpiredAsync(expired, unitOfWork: null, cancellationToken);
        }
        catch
        {
            await unitOfWork.RollbackAsync(cancellationToken);
            throw;
        }
    }

    private async Task AuditExpiredAsync(
        IReadOnlyList<RiskExceptionRecord>? expired,
        IArchLucidUnitOfWork? unitOfWork,
        CancellationToken cancellationToken)
    {
        if (expired is null || expired.Count == 0)
            return;

        foreach (RiskExceptionRecord record in expired)
        {
            AuditEvent expiredAudit = new()
            {
                EventType = AuditEventTypes.RiskExceptionExpired,
                ActorUserId = "system",
                ActorUserName = "system",
                TenantId = record.TenantId,
                WorkspaceId = record.WorkspaceId,
                ProjectId = record.ProjectId,
                RunId = record.RunId,
                DataJson = JsonSerializer.Serialize(
                    new { record.RiskExceptionId, record.FindingId, record.ExpiresAtUtc },
                    AuditJsonSerializationOptions.Instance),
            };

            await LogRequiredAsync(
                expiredAudit,
                $"RiskExceptionExpired:{record.RiskExceptionId:N}",
                unitOfWork,
                cancellationToken);
        }
    }

    private Task LogRequiredAsync(
        AuditEvent auditEvent,
        string operationLabel,
        IArchLucidUnitOfWork? unitOfWork,
        CancellationToken cancellationToken)
    {
        return DurableAuditLogRetry.LogOrThrowAsync(
            ct => unitOfWork is null
                ? auditService.LogAsync(auditEvent, ct)
                : auditService.LogAsync(auditEvent, unitOfWork, ct),
            logger,
            operationLabel,
            cancellationToken,
            auditEventTypeForMetrics: auditEvent.EventType);
    }

    private Task LogRequiredAsync(AuditEvent auditEvent, string operationLabel, CancellationToken cancellationToken) =>
        LogRequiredAsync(auditEvent, operationLabel, unitOfWork: null, cancellationToken);
}
