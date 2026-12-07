using System.Data;

using ArchLucid.Contracts.Architecture;
using ArchLucid.Core.Persistence.ApplicationPorts.Architecture;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;

using Microsoft.Extensions.Logging;

namespace ArchLucid.Application.Architecture;

/// <summary>
///     Co-commits restrict-to-shares identity updates with Required durable audit (INV-003 / TB-956).
/// </summary>
public sealed class ArchitectureRestrictToSharesService(
    IArchitectureIdentityRepository architectureIdentityRepository,
    IArchitectureShareRepository shareRepository,
    IArchLucidUnitOfWorkFactory unitOfWorkFactory,
    ArchitectureShareAuditSupport auditSupport,
    ILogger<ArchitectureRestrictToSharesService> logger) : IArchitectureRestrictToSharesService
{
    private readonly IArchitectureIdentityRepository _architectureIdentityRepository =
        architectureIdentityRepository ?? throw new ArgumentNullException(nameof(architectureIdentityRepository));

    private readonly IArchitectureShareRepository _shareRepository =
        shareRepository ?? throw new ArgumentNullException(nameof(shareRepository));

    private readonly IArchLucidUnitOfWorkFactory _unitOfWorkFactory =
        unitOfWorkFactory ?? throw new ArgumentNullException(nameof(unitOfWorkFactory));

    private readonly ArchitectureShareAuditSupport _auditSupport =
        auditSupport ?? throw new ArgumentNullException(nameof(auditSupport));

    private readonly ILogger<ArchitectureRestrictToSharesService> _logger =
        logger ?? throw new ArgumentNullException(nameof(logger));

    public async Task<ArchitectureRestrictToSharesSetResult> SetAsync(
        ScopeContext scope,
        Guid architectureId,
        bool restrictToShares,
        bool confirmOptIn,
        Guid actorUserId,
        string grantedBy,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentException.ThrowIfNullOrWhiteSpace(grantedBy);

        if (!await ArchitectureExistsAsync(scope, architectureId, cancellationToken))
            return ArchitectureRestrictToSharesSetResult.ArchitectureNotFound();

        if (restrictToShares && !confirmOptIn)
            return ArchitectureRestrictToSharesSetResult.ConfirmationRequired();

        if (restrictToShares && actorUserId == Guid.Empty)
            return ArchitectureRestrictToSharesSetResult.ActorUserRequired();

        string actor = grantedBy.Trim();
        ArchitectureShareRecord? autoAdminShare = null;
        bool actorAdminShareInserted = false;

        if (restrictToShares)
        {
            int shareCount = await _shareRepository.CountByArchitectureIdAsync(scope, architectureId, cancellationToken);
            actorAdminShareInserted = shareCount == 0;

            if (actorAdminShareInserted)
            {
                DateTime grantedUtc = TimeProvider.System.GetUtcNow().UtcDateTime;

                autoAdminShare = new ArchitectureShareRecord
                {
                    ArchitectureId = architectureId,
                    ActorOid = ArchitectureSharePlatformUserActorOid.FromUserId(actorUserId),
                    Role = ArchitectureShareRoles.Admin,
                    GrantedBy = actor,
                    GrantedUtc = grantedUtc,
                };
            }
        }

        string operationLabel = $"ArchitectureRestrictToSharesSet:{architectureId:N}:{restrictToShares}";
        await using IArchLucidUnitOfWork unitOfWork = await _unitOfWorkFactory.CreateAsync(cancellationToken);

        if (unitOfWork.SupportsExternalTransaction)
        {
            try
            {
                ArchitectureRestrictToSharesSetResult? notFound =
                    await ApplyIdentityAndOptionalShareAsync(
                        scope,
                        architectureId,
                        restrictToShares,
                        autoAdminShare,
                        bootstrapShareBeforeIdentity: false,
                        cancellationToken,
                        unitOfWork.Connection,
                        unitOfWork.Transaction);

                if (notFound is not null)
                {
                    await TryRollbackAfterFailureAsync(unitOfWork, operationLabel);
                    return notFound;
                }

                await _auditSupport.LogRestrictToSharesChangedInUnitOfWorkAsync(
                    scope,
                    actor,
                    architectureId,
                    restrictToShares,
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
                ArchitectureRestrictToSharesSetResult? notFound =
                    await ApplyIdentityAndOptionalShareAsync(
                        scope,
                        architectureId,
                        restrictToShares,
                        autoAdminShare,
                        bootstrapShareBeforeIdentity: true,
                        cancellationToken,
                        connection: null,
                        transaction: null);

                if (notFound is not null)
                {
                    await TryRollbackAfterFailureAsync(unitOfWork, operationLabel);
                    return notFound;
                }

                // Restrict mutation already applied on the InMemory path; do not let request cancellation
                // abort CommitAsync and skip the Required audit that follows.
                await unitOfWork.CommitAsync(CancellationToken.None);
            }
            catch
            {
                await TryRollbackAfterFailureAsync(unitOfWork, operationLabel);
                throw;
            }

            // Fail-closed Required audit after domain commit; intentional CancellationToken.None (INV-003).
            await _auditSupport.LogRestrictToSharesChangedAsync(
                scope,
                actor,
                architectureId,
                restrictToShares,
                CancellationToken.None);
        }

        return ArchitectureRestrictToSharesSetResult.Success(
            new ArchitectureRestrictToSharesResponse
            {
                ArchitectureId = architectureId,
                RestrictToShares = restrictToShares,
                ActorAdminShareInserted = actorAdminShareInserted,
            });
    }

    private async Task<ArchitectureRestrictToSharesSetResult?> ApplyIdentityAndOptionalShareAsync(
        ScopeContext scope,
        Guid architectureId,
        bool restrictToShares,
        ArchitectureShareRecord? autoAdminShare,
        bool bootstrapShareBeforeIdentity,
        CancellationToken cancellationToken,
        IDbConnection? connection,
        IDbTransaction? transaction)
    {
        if (bootstrapShareBeforeIdentity && autoAdminShare is not null)
        {
            // InMemory / non-enlisted: persist bootstrap admin share before enabling restrict so a failed
            // Upsert cannot leave restrict enabled without any admin share (lockout).
            await _shareRepository.UpsertAsync(
                scope,
                autoAdminShare,
                cancellationToken,
                connection,
                transaction);

            bool updatedAfterShare = await _architectureIdentityRepository.TrySetRestrictToSharesAsync(
                scope,
                architectureId,
                restrictToShares,
                cancellationToken,
                connection,
                transaction);

            if (!updatedAfterShare)
                return ArchitectureRestrictToSharesSetResult.ArchitectureNotFound();

            return null;
        }

        // SQL enlisted: identity first so a missing architecture does not leave an orphan bootstrap share.
        bool updated = await _architectureIdentityRepository.TrySetRestrictToSharesAsync(
            scope,
            architectureId,
            restrictToShares,
            cancellationToken,
            connection,
            transaction);

        if (!updated)
            return ArchitectureRestrictToSharesSetResult.ArchitectureNotFound();

        if (autoAdminShare is not null)
        {
            await _shareRepository.UpsertAsync(
                scope,
                autoAdminShare,
                cancellationToken,
                connection,
                transaction);
        }

        return null;
    }

    private async Task TryRollbackAfterFailureAsync(IArchLucidUnitOfWork unitOfWork, string operationLabel)
    {
        try
        {
            // Rollback must complete even when the caller's token is cancelled.
            await unitOfWork.RollbackAsync(CancellationToken.None);
        }
        catch (Exception rollbackError)
        {
            _logger.LogWarning(
                rollbackError,
                "Architecture restrict-to-shares {Operation} rollback failed; continuing with the failure outcome.",
                operationLabel);
        }
    }

    private async Task<bool> ArchitectureExistsAsync(
        ScopeContext scope,
        Guid architectureId,
        CancellationToken cancellationToken)
    {
        ArchitectureIdentityRecord? identity = await _architectureIdentityRepository.GetByIdAsync(
            scope,
            architectureId,
            cancellationToken);

        return identity is not null;
    }
}
