using ArchLucid.Contracts.Architecture;
using ArchLucid.Core.Persistence.ApplicationPorts.Architecture;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;

using Microsoft.Extensions.Logging;

namespace ArchLucid.Application.Architecture;

public sealed class ArchitectureShareService(
    IArchitectureIdentityRepository architectureIdentityRepository,
    IArchitectureShareRepository shareRepository,
    IArchLucidUnitOfWorkFactory unitOfWorkFactory,
    ArchitectureShareAuditSupport auditSupport,
    ILogger<ArchitectureShareService> logger) : IArchitectureShareService
{
    private readonly IArchitectureIdentityRepository _architectureIdentityRepository =
        architectureIdentityRepository ?? throw new ArgumentNullException(nameof(architectureIdentityRepository));

    private readonly IArchitectureShareRepository _shareRepository =
        shareRepository ?? throw new ArgumentNullException(nameof(shareRepository));

    private readonly IArchLucidUnitOfWorkFactory _unitOfWorkFactory =
        unitOfWorkFactory ?? throw new ArgumentNullException(nameof(unitOfWorkFactory));

    private readonly ArchitectureShareAuditSupport _auditSupport =
        auditSupport ?? throw new ArgumentNullException(nameof(auditSupport));

    private readonly ILogger<ArchitectureShareService> _logger =
        logger ?? throw new ArgumentNullException(nameof(logger));

    public async Task<ArchitectureShareListResponse?> TryListSharesAsync(
        ScopeContext scope,
        Guid architectureId,
        string actorOid,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentException.ThrowIfNullOrWhiteSpace(actorOid);

        ArchitectureIdentityRecord? architecture = await _architectureIdentityRepository.GetByIdAsync(
            scope,
            architectureId,
            cancellationToken);

        if (architecture is null)
            return null;

        ArchitectureShareRecord? actorShare = await _shareRepository.TryGetAsync(
            scope,
            architectureId,
            actorOid,
            cancellationToken);

        if (!ArchitectureShareAccessEvaluator.CanView(architecture, actorShare))
            return null;

        if (!ArchitectureShareAccessEvaluator.CanAdmin(architecture, actorShare))
            return null;

        return await BuildListResponseAsync(scope, architecture, cancellationToken);
    }

    public async Task<ArchitectureShareMutationResult> PutShareAsync(
        ScopeContext scope,
        Guid architectureId,
        PutArchitectureShareRequest request,
        string actorDisplayName,
        string actorOid,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(actorDisplayName);
        ArgumentException.ThrowIfNullOrWhiteSpace(actorOid);

        if (!ArchitectureShareActorValidation.TryValidateUserActorOid(request.ActorOid, out string targetActorOid, out string? actorValidationReason))
        {
            if (string.Equals(
                    actorValidationReason,
                    ArchitectureShareActorValidation.GroupShareRejectedMessage,
                    StringComparison.Ordinal))
            {
                return ArchitectureShareMutationResult.ScimGroupNotSupported();
            }

            return ArchitectureShareMutationResult.ValidationFailed(actorValidationReason!);
        }

        if (!Contracts.Architecture.ArchitectureShareRoles.IsKnownRole(request.Role))
            return ArchitectureShareMutationResult.ValidationFailed("Role must be View, Decide, or Admin.");

        ArchitectureIdentityRecord? architecture = await _architectureIdentityRepository.GetByIdAsync(
            scope,
            architectureId,
            cancellationToken);

        if (architecture is null)
            return ArchitectureShareMutationResult.ArchitectureNotFound();

        ArchitectureShareRecord? actorShare = await _shareRepository.TryGetAsync(
            scope,
            architectureId,
            actorOid,
            cancellationToken);

        if (!ArchitectureShareAccessEvaluator.CanAdmin(architecture, actorShare))
            return ArchitectureShareMutationResult.NotAuthorized();

        string normalizedRole = Contracts.Architecture.ArchitectureShareRoles.NormalizeRole(request.Role);
        string actor = actorDisplayName.Trim();
        DateTime grantedUtc = TimeProvider.System.GetUtcNow().UtcDateTime;

        ArchitectureShareRecord shareRecord = new()
        {
            ArchitectureId = architectureId,
            ActorOid = targetActorOid,
            Role = normalizedRole,
            GrantedBy = actor,
            GrantedUtc = grantedUtc,
        };

        await using IArchLucidUnitOfWork unitOfWork = await _unitOfWorkFactory.CreateAsync(cancellationToken);
        string operationLabel = $"ArchitectureShareGranted:{architectureId:N}:{targetActorOid}";

        if (unitOfWork.SupportsExternalTransaction)
        {
            try
            {
                await _shareRepository.UpsertAsync(
                    scope,
                    shareRecord,
                    cancellationToken,
                    unitOfWork.Connection,
                    unitOfWork.Transaction);
                await _auditSupport.LogShareGrantedInUnitOfWorkAsync(
                    scope,
                    actor,
                    architectureId,
                    targetActorOid,
                    normalizedRole,
                    unitOfWork,
                    cancellationToken);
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
                await _shareRepository.UpsertAsync(scope, shareRecord, cancellationToken);
                await unitOfWork.CommitAsync(cancellationToken);
            }
            catch
            {
                await TryRollbackAfterFailureAsync(unitOfWork, operationLabel);
                throw;
            }

            // InMemory UoW cannot enlist durable audit; share row is already committed above.
            // The request still fails when Required audit cannot be recorded (INV-003), with the share left committed.
            await _auditSupport.LogShareGrantedAsync(
                scope,
                actor,
                architectureId,
                targetActorOid,
                normalizedRole,
                cancellationToken);
        }

        ArchitectureShareListResponse response = await BuildListResponseAsync(scope, architecture, cancellationToken);

        return ArchitectureShareMutationResult.Success(response);
    }

    public async Task<ArchitectureShareMutationResult> RevokeShareAsync(
        ScopeContext scope,
        Guid architectureId,
        string targetActorOid,
        string actorDisplayName,
        string actorOid,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentException.ThrowIfNullOrWhiteSpace(actorDisplayName);
        ArgumentException.ThrowIfNullOrWhiteSpace(actorOid);

        if (!ArchitectureShareActorValidation.TryValidateUserActorOid(targetActorOid, out string normalizedTargetActorOid, out string? actorValidationReason))
            return ArchitectureShareMutationResult.ValidationFailed(actorValidationReason!);

        ArchitectureIdentityRecord? architecture = await _architectureIdentityRepository.GetByIdAsync(
            scope,
            architectureId,
            cancellationToken);

        if (architecture is null)
            return ArchitectureShareMutationResult.ArchitectureNotFound();

        ArchitectureShareRecord? actorShare = await _shareRepository.TryGetAsync(
            scope,
            architectureId,
            actorOid,
            cancellationToken);

        if (!ArchitectureShareAccessEvaluator.CanAdmin(architecture, actorShare))
            return ArchitectureShareMutationResult.NotAuthorized();

        string actor = actorDisplayName.Trim();
        await using IArchLucidUnitOfWork unitOfWork = await _unitOfWorkFactory.CreateAsync(cancellationToken);
        string operationLabel = $"ArchitectureShareRevoked:{architectureId:N}:{normalizedTargetActorOid}";

        if (unitOfWork.SupportsExternalTransaction)
        {
            try
            {
                await _shareRepository.TryDeleteAsync(
                    scope,
                    architectureId,
                    normalizedTargetActorOid,
                    cancellationToken,
                    unitOfWork.Connection,
                    unitOfWork.Transaction);
                await _auditSupport.LogShareRevokedInUnitOfWorkAsync(
                    scope,
                    actor,
                    architectureId,
                    normalizedTargetActorOid,
                    unitOfWork,
                    cancellationToken);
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
                await _shareRepository.TryDeleteAsync(
                    scope,
                    architectureId,
                    normalizedTargetActorOid,
                    cancellationToken);
                await unitOfWork.CommitAsync(cancellationToken);
            }
            catch
            {
                await TryRollbackAfterFailureAsync(unitOfWork, operationLabel);
                throw;
            }

            // InMemory UoW cannot enlist durable audit; revoke row is already committed above.
            // The request still fails when Required audit cannot be recorded (INV-003), with the revoke left committed.
            await _auditSupport.LogShareRevokedAsync(
                scope,
                actor,
                architectureId,
                normalizedTargetActorOid,
                cancellationToken);
        }

        ArchitectureShareListResponse response = await BuildListResponseAsync(scope, architecture, cancellationToken);

        return ArchitectureShareMutationResult.Success(response);
    }

    public async Task<ArchitectureShareMutationResult> PatchRestrictToSharesAsync(
        ScopeContext scope,
        Guid architectureId,
        PatchArchitectureRestrictToSharesRequest request,
        string actorDisplayName,
        string actorOid,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(actorDisplayName);
        ArgumentException.ThrowIfNullOrWhiteSpace(actorOid);

        ArchitectureIdentityRecord? architecture = await _architectureIdentityRepository.GetByIdAsync(
            scope,
            architectureId,
            cancellationToken);

        if (architecture is null)
            return ArchitectureShareMutationResult.ArchitectureNotFound();

        ArchitectureShareRecord? actorShare = await _shareRepository.TryGetAsync(
            scope,
            architectureId,
            actorOid,
            cancellationToken);

        if (!ArchitectureShareAccessEvaluator.CanAdmin(architecture, actorShare))
            return ArchitectureShareMutationResult.NotAuthorized();

        if (request.RestrictToShares && !request.ConfirmRestrict)
        {
            return ArchitectureShareMutationResult.ValidationFailed(
                "Confirm restrict-to-shares before hiding this architecture from unshared workspace members.");
        }

        string actor = actorDisplayName.Trim();
        ArchitectureShareRecord? autoAdminShare = null;

        if (request.RestrictToShares)
        {
            int shareCount = await _shareRepository.CountByArchitectureIdAsync(scope, architectureId, cancellationToken);

            if (shareCount == 0)
            {
                DateTime grantedUtc = TimeProvider.System.GetUtcNow().UtcDateTime;

                autoAdminShare = new ArchitectureShareRecord
                {
                    ArchitectureId = architectureId,
                    ActorOid = actorOid.Trim(),
                    Role = Contracts.Architecture.ArchitectureShareRoles.Admin,
                    GrantedBy = actor,
                    GrantedUtc = grantedUtc,
                };
            }
        }

        await using IArchLucidUnitOfWork unitOfWork = await _unitOfWorkFactory.CreateAsync(cancellationToken);
        string operationLabel = $"ArchitectureRestrictToShares:{architectureId:N}:{request.RestrictToShares}";
        bool updated;

        if (unitOfWork.SupportsExternalTransaction)
        {
            try
            {
                if (autoAdminShare is not null)
                {
                    await _shareRepository.UpsertAsync(
                        scope,
                        autoAdminShare,
                        cancellationToken,
                        unitOfWork.Connection,
                        unitOfWork.Transaction);
                }

                updated = await _architectureIdentityRepository.TrySetRestrictToSharesAsync(
                    scope,
                    architectureId,
                    request.RestrictToShares,
                    cancellationToken,
                    unitOfWork.Connection,
                    unitOfWork.Transaction);

                if (!updated)
                {
                    await TryRollbackAfterFailureAsync(unitOfWork, operationLabel);
                    return ArchitectureShareMutationResult.ArchitectureNotFound();
                }

                await _auditSupport.LogRestrictToSharesChangedInUnitOfWorkAsync(
                    scope,
                    actor,
                    architectureId,
                    request.RestrictToShares,
                    unitOfWork,
                    cancellationToken);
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
                updated = await _architectureIdentityRepository.TrySetRestrictToSharesAsync(
                    scope,
                    architectureId,
                    request.RestrictToShares,
                    cancellationToken);

                if (!updated)
                {
                    await TryRollbackAfterFailureAsync(unitOfWork, operationLabel);
                    return ArchitectureShareMutationResult.ArchitectureNotFound();
                }

                if (autoAdminShare is not null)
                {
                    await _shareRepository.UpsertAsync(scope, autoAdminShare, cancellationToken);
                }

                await unitOfWork.CommitAsync(cancellationToken);
            }
            catch
            {
                await TryRollbackAfterFailureAsync(unitOfWork, operationLabel);
                throw;
            }

            // InMemory UoW cannot enlist durable audit; restrict mutation is already committed above.
            // The request still fails when Required audit cannot be recorded (INV-003), with the restrict left committed.
            await _auditSupport.LogRestrictToSharesChangedAsync(
                scope,
                actor,
                architectureId,
                request.RestrictToShares,
                cancellationToken);
        }

        architecture.RestrictToShares = request.RestrictToShares;

        ArchitectureShareListResponse response = await BuildListResponseAsync(scope, architecture, cancellationToken);

        return ArchitectureShareMutationResult.Success(response);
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
                "Architecture share {Operation} rollback failed; propagating the original failure.",
                operationLabel);
        }
    }

    private async Task<ArchitectureShareListResponse> BuildListResponseAsync(
        ScopeContext scope,
        ArchitectureIdentityRecord architecture,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<ArchitectureShareRecord> shares = await _shareRepository.ListByArchitectureIdAsync(
            scope,
            architecture.ArchitectureId,
            cancellationToken);

        return new ArchitectureShareListResponse
        {
            ArchitectureId = architecture.ArchitectureId,
            RestrictToShares = architecture.RestrictToShares,
            Shares = shares
                .Select(share => new ArchitectureShareResponse
                {
                    ArchitectureId = share.ArchitectureId,
                    ActorOid = share.ActorOid,
                    Role = share.Role,
                    GrantedBy = share.GrantedBy,
                    GrantedUtc = share.GrantedUtc,
                    RowVersionBase64 = share.RowVersion is null ? null : Convert.ToBase64String(share.RowVersion),
                })
                .ToList(),
        };
    }
}
