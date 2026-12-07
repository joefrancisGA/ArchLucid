using ArchLucid.Contracts.Architecture;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Persistence.ApplicationPorts.Architecture;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.Architecture;

public sealed class ArchitectureInventoryBindingService(
    IArchitectureIdentityRepository architectureIdentityRepository,
    IAzureInventorySnapshotRepository snapshotRepository,
    IArchitectureInventoryBindingRepository bindingRepository,
    IArchLucidUnitOfWorkFactory unitOfWorkFactory,
    ArchitectureInventoryBindingAuditSupport auditSupport) : IArchitectureInventoryBindingService
{
    private readonly IArchitectureIdentityRepository _architectureIdentityRepository =
        architectureIdentityRepository ?? throw new ArgumentNullException(nameof(architectureIdentityRepository));

    private readonly IAzureInventorySnapshotRepository _snapshotRepository =
        snapshotRepository ?? throw new ArgumentNullException(nameof(snapshotRepository));

    private readonly IArchitectureInventoryBindingRepository _bindingRepository =
        bindingRepository ?? throw new ArgumentNullException(nameof(bindingRepository));

    private readonly IArchLucidUnitOfWorkFactory _unitOfWorkFactory =
        unitOfWorkFactory ?? throw new ArgumentNullException(nameof(unitOfWorkFactory));

    private readonly ArchitectureInventoryBindingAuditSupport _auditSupport =
        auditSupport ?? throw new ArgumentNullException(nameof(auditSupport));

    public async Task<ArchitectureInventoryBindingResponse?> TryGetBindingAsync(
        ScopeContext scope,
        Guid architectureId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);

        if (!await ArchitectureExistsAsync(scope, architectureId, cancellationToken))
            return null;

        ArchitectureInventoryBindingRecord? binding = await _bindingRepository.TryGetByArchitectureIdAsync(
            scope,
            architectureId,
            cancellationToken);

        if (binding is null)
        {
            return new ArchitectureInventoryBindingResponse
            {
                ArchitectureId = architectureId,
                IsBound = false,
            };
        }

        return await MapBindingAsync(scope, binding, cancellationToken);
    }

    public async Task<ArchitectureInventoryBindingAttachResult> AttachAsync(
        ScopeContext scope,
        Guid architectureId,
        Guid snapshotId,
        string boundBy,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);

        if (string.IsNullOrWhiteSpace(boundBy))
            throw new ArgumentException("boundBy is required.", nameof(boundBy));

        if (!await ArchitectureExistsAsync(scope, architectureId, cancellationToken))
            return ArchitectureInventoryBindingAttachResult.ArchitectureNotFound();

        AzureInventorySnapshotRecord? snapshot = await _snapshotRepository.TryGetBySnapshotIdAsync(
            scope,
            snapshotId,
            cancellationToken);

        if (snapshot is null)
            return ArchitectureInventoryBindingAttachResult.SnapshotNotFound();

        string actor = boundBy.Trim();
        DateTime boundUtc = TimeProvider.System.GetUtcNow().UtcDateTime;

        ArchitectureInventoryBindingRecord record = new()
        {
            ArchitectureId = architectureId,
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ScopeProjectId = scope.ProjectId,
            SnapshotId = snapshotId,
            BoundBy = actor,
            BoundUtc = boundUtc,
        };

        await using IArchLucidUnitOfWork unitOfWork = await _unitOfWorkFactory.CreateAsync(cancellationToken);

        if (unitOfWork.SupportsExternalTransaction)
        {
            try
            {
                await _bindingRepository.UpsertAsync(
                    record,
                    cancellationToken,
                    unitOfWork.Connection,
                    unitOfWork.Transaction);
                await _auditSupport.LogSnapshotBoundInUnitOfWorkAsync(
                    scope,
                    actor,
                    architectureId,
                    snapshotId,
                    unitOfWork,
                    cancellationToken);
                await unitOfWork.CommitAsync(cancellationToken);
            }
            catch
            {
                await unitOfWork.RollbackAsync(cancellationToken);
                throw;
            }
        }
        else
        {
            try
            {
                await _bindingRepository.UpsertAsync(record, cancellationToken);
                await unitOfWork.CommitAsync(cancellationToken);
            }
            catch
            {
                await unitOfWork.RollbackAsync(cancellationToken);
                throw;
            }

            // InMemory UoW cannot enlist durable audit; binding row is already committed above.
            // Still fail closed to the caller when Required audit cannot be recorded (INV-003).
            await _auditSupport.LogSnapshotBoundAsync(
                scope,
                actor,
                architectureId,
                snapshotId,
                cancellationToken);
        }

        ArchitectureInventoryBindingResponse response = await MapBindingAsync(
            scope,
            record,
            cancellationToken,
            snapshot);

        return ArchitectureInventoryBindingAttachResult.Success(response);
    }

    public async Task<bool> TryDetachAsync(
        ScopeContext scope,
        Guid architectureId,
        string detachedBy,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);

        if (string.IsNullOrWhiteSpace(detachedBy))
            throw new ArgumentException("detachedBy is required.", nameof(detachedBy));

        if (!await ArchitectureExistsAsync(scope, architectureId, cancellationToken))
            return false;

        string actor = detachedBy.Trim();
        await using IArchLucidUnitOfWork unitOfWork = await _unitOfWorkFactory.CreateAsync(cancellationToken);
        bool detached;

        if (unitOfWork.SupportsExternalTransaction)
        {
            try
            {
                detached = await _bindingRepository.TryDeleteByArchitectureIdAsync(
                    scope,
                    architectureId,
                    cancellationToken,
                    unitOfWork.Connection,
                    unitOfWork.Transaction);

                if (detached)
                {
                    await _auditSupport.LogSnapshotDetachedInUnitOfWorkAsync(
                        scope,
                        actor,
                        architectureId,
                        unitOfWork,
                        cancellationToken);
                }

                await unitOfWork.CommitAsync(cancellationToken);
            }
            catch
            {
                await unitOfWork.RollbackAsync(cancellationToken);
                throw;
            }
        }
        else
        {
            try
            {
                detached = await _bindingRepository.TryDeleteByArchitectureIdAsync(
                    scope,
                    architectureId,
                    cancellationToken);
                await unitOfWork.CommitAsync(cancellationToken);
            }
            catch
            {
                await unitOfWork.RollbackAsync(cancellationToken);
                throw;
            }

            if (detached)
            {
                // InMemory UoW cannot enlist durable audit; detach row is already committed above.
                // Still fail closed to the caller when Required audit cannot be recorded (INV-003).
                await _auditSupport.LogSnapshotDetachedAsync(
                    scope,
                    actor,
                    architectureId,
                    cancellationToken);
            }
        }

        return detached;
    }

    private async Task<bool> ArchitectureExistsAsync(
        ScopeContext scope,
        Guid architectureId,
        CancellationToken cancellationToken)
    {
        ArchitectureIdentityRecord? architecture = await _architectureIdentityRepository.GetByIdAsync(
            scope,
            architectureId,
            cancellationToken);

        return architecture is not null;
    }

    private async Task<ArchitectureInventoryBindingResponse> MapBindingAsync(
        ScopeContext scope,
        ArchitectureInventoryBindingRecord binding,
        CancellationToken cancellationToken,
        AzureInventorySnapshotRecord? snapshot = null)
    {
        snapshot ??= await _snapshotRepository.TryGetBySnapshotIdAsync(
            scope,
            binding.SnapshotId,
            cancellationToken);

        return new ArchitectureInventoryBindingResponse
        {
            ArchitectureId = binding.ArchitectureId,
            IsBound = true,
            SnapshotId = binding.SnapshotId,
            BoundBy = binding.BoundBy,
            BoundUtc = binding.BoundUtc,
            SnapshotCapturedUtc = snapshot?.CapturedUtc,
            SnapshotSubscriptionName = snapshot?.SubscriptionName,
        };
    }
}
