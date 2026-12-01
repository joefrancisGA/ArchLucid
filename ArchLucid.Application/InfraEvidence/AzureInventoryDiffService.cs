using ArchLucid.Application.InfraEvidence.AuditEvidence;
using ArchLucid.Application.Analysis;

using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

using Microsoft.Extensions.Logging;

namespace ArchLucid.Application.InfraEvidence;

public sealed class AzureInventoryDiffService(
    IAzureInventorySnapshotRepository snapshotRepository,
    IAzureInventoryDiffRepository diffRepository,
    IEnumerable<IAzureInventoryDiffConsumer> diffConsumers,
    ILogger<AzureInventoryDiffService> logger) : IAzureInventoryDiffService
{
    public async Task<AzureInventoryDiffComputeResult> ComputeAndPersistDiffAsync(
        ScopeContext scope,
        Guid snapshotAId,
        Guid snapshotBId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);
        using IDisposable analysisRun = SecureNowAnalysisRun.JoinOrBegin();

        try
        {
            AzureInventorySnapshotDetailReadModel? snapshotA =
                (await SecureNowAnalysisRun.LoadAsync(snapshotRepository, scope, snapshotAId, cancellationToken)
                    .ConfigureAwait(false))?.Snapshot;

            AzureInventorySnapshotDetailReadModel? snapshotB =
                (await SecureNowAnalysisRun.LoadAsync(snapshotRepository, scope, snapshotBId, cancellationToken)
                    .ConfigureAwait(false))?.Snapshot;

            if (snapshotA is null || snapshotB is null)
            {
                return new AzureInventoryDiffComputeResult
                {
                    Succeeded = false,
                    ErrorMessage = "One or both snapshot headers were not found in the current scope.",
                };
            }

            if (!string.Equals(snapshotA.Header.SubscriptionId, snapshotB.Header.SubscriptionId, StringComparison.OrdinalIgnoreCase))
            {
                return new AzureInventoryDiffComputeResult
                {
                    Succeeded = false,
                    ErrorMessage = "Snapshots must belong to the same Azure subscription.",
                };
            }

            // A missing observation in an incomplete capture is not evidence of removal.
            // Check both captures even when replaying a previously persisted diff.

            if (snapshotA.Header.CaptureStatus != AzureInventoryCaptureStatus.Succeeded
                || snapshotB.Header.CaptureStatus != AzureInventoryCaptureStatus.Succeeded)
            {
                // Keep the ordinary diff failure for unrelated inventory. If a former
                // public address is absent, a partial capture must not trigger fallback.
                RequirePublicIpRemovalEvidence(scope, snapshotAId, snapshotA, snapshotBId, snapshotB,
                    AzureInventoryDiffComparer.Compare(snapshotA, snapshotB, snapshotAId, snapshotBId));
                return new AzureInventoryDiffComputeResult
                {
                    Succeeded = false,
                    ErrorMessage = "Insufficient evidence: both snapshot captures must have succeeded before computing or replaying an inventory diff.",
                };
            }

            AzureInventoryDiffSummaryRecord? existing =
                await diffRepository.TryGetBySnapshotPairAsync(scope, snapshotAId, snapshotBId, cancellationToken);

            if (existing is not null)
            {
                IReadOnlyList<AzureInventoryChangeRecord> existingChanges =
                    await diffRepository.ListChangesByDiffIdAsync(scope, existing.DiffId, cancellationToken);

                RequirePublicIpRemovalEvidence(scope, snapshotAId, snapshotA, snapshotBId, snapshotB, existingChanges);

                bool consumerFanOutSucceeded =
                    await NotifyDiffConsumersAsync(existing, existingChanges, cancellationToken);

                return new AzureInventoryDiffComputeResult
                {
                    Succeeded = true,
                    WasExisting = true,
                    DiffId = existing.DiffId,
                    Summary = existing,
                    Changes = existingChanges,
                    ConsumerFanOutSucceeded = consumerFanOutSucceeded,
                };
            }

            // The topology hash omits evidence such as tags and role assignments.
            List<AzureInventoryChangeRecord> changes = AzureInventoryChangeAttributionResolver.Enrich(
                AzureInventoryDiffComparer.Compare(snapshotA, snapshotB, snapshotAId, snapshotBId),
                snapshotA,
                snapshotB);

            RequirePublicIpRemovalEvidence(scope, snapshotAId, snapshotA, snapshotBId, snapshotB, changes);

            if (changes.Count == 0)
            {
                return await PersistEmptyDiffAsync(scope, snapshotAId, snapshotBId, snapshotA.Header.SubscriptionId, cancellationToken);
            }

            Guid diffId = Guid.NewGuid();
            AzureInventoryDiffSummaryRecord summary = BuildSummary(diffId, changes, snapshotAId, snapshotBId, snapshotA.Header.SubscriptionId);

            AzureInventoryDiffPersistResult persisted = await diffRepository.InsertDiffAsync(
                scope,
                new AzureInventoryDiffPersistRequest
                {
                    DiffId = diffId,
                    SnapshotAId = snapshotAId,
                    SnapshotBId = snapshotBId,
                    SubscriptionId = snapshotA.Header.SubscriptionId,
                    Summary = summary,
                    Changes = changes,
                },
                cancellationToken);

            return await CompletePersistedDiffAsync(scope, persisted, changes, cancellationToken);
        }
        catch (Exception ex) when (ex is not (OperationCanceledException or AnalysisStageExecutionException))
        {
            logger.LogWarning(
                ex,
                "Azure inventory diff failed for SnapshotA={SnapshotAId} SnapshotB={SnapshotBId}.",
                snapshotAId,
                snapshotBId);

            return new AzureInventoryDiffComputeResult
            {
                Succeeded = false,
                ErrorMessage = ex.Message,
            };
        }
    }

    private static void RequirePublicIpRemovalEvidence(
        ScopeContext scope, Guid priorId, AzureInventorySnapshotDetailReadModel prior,
        Guid targetId, AzureInventorySnapshotDetailReadModel target,
        IReadOnlyList<AzureInventoryChangeRecord> changes)
    {
        if (changes.Any(SecureNowArchitectNeighborhoodExpander.IsPublicIpRemoval)
            && !SecureNowArchitectNeighborhoodExpander.CapturesSupportPublicIpRemoval(
                scope, priorId, prior.Header, targetId, target.Header))
        {
            // Full and versioned recompute can skip the neighborhood consumer. Do not turn an
            // incomplete removal into a normal diff failure that the coordinator may fall back from.
            throw new AnalysisStageExecutionException("securenow.public_ip_removal_evidence", AnalysisStageOutcome.Failed);
        }
    }

    private async Task<bool> NotifyDiffConsumersAsync(
        AzureInventoryDiffSummaryRecord summary,
        IReadOnlyList<AzureInventoryChangeRecord> changes,
        CancellationToken cancellationToken)
    {
        bool allConsumersSucceeded = true;

        foreach (IAzureInventoryDiffConsumer consumer in diffConsumers)
        {
            try
            {
                if (SecureNowAnalysisRun.ExecutionBudget is { RecoverySession: not null } budget &&
                    consumer is AuditContinuousReadinessDiffConsumer)
                {
                    budget.RecoverySession.BindDiff(summary.DiffId, summary.SnapshotAId, summary.SnapshotBId);
                    await budget.ExecuteAsync("securenow.audit_readiness",
                        token => consumer.OnDiffComputedAsync(summary, changes, token), cancellationToken);
                }
                else if (SecureNowAnalysisRun.ExecutionBudget?.RecoverySession is not null &&
                         consumer is not SecureNowArchitectDiffConsumer)
                {
                    throw new AnalysisStageExecutionException("securenow.diff_consumer", AnalysisStageOutcome.Failed);
                }
                else
                {
                    await consumer.OnDiffComputedAsync(summary, changes, cancellationToken);
                }
            }
            catch (Exception ex) when (ex is not AnalysisStageExecutionException &&
                                       (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested))
            {
                allConsumersSucceeded = false;

                logger.LogWarning(
                    ex,
                    "Azure inventory diff consumer {ConsumerType} failed for DiffId={DiffId}.",
                    consumer.GetType().Name,
                    summary.DiffId);
            }
        }

        return allConsumersSucceeded;
    }

    private async Task<AzureInventoryDiffComputeResult> PersistEmptyDiffAsync(
        ScopeContext scope,
        Guid snapshotAId,
        Guid snapshotBId,
        string? subscriptionId,
        CancellationToken cancellationToken)
    {
        Guid diffId = Guid.NewGuid();
        AzureInventoryDiffSummaryRecord summary = BuildSummary(diffId, [], snapshotAId, snapshotBId, subscriptionId);

        AzureInventoryDiffPersistResult persisted = await diffRepository.InsertDiffAsync(
            scope,
            new AzureInventoryDiffPersistRequest
            {
                DiffId = diffId,
                SnapshotAId = snapshotAId,
                SnapshotBId = snapshotBId,
                SubscriptionId = subscriptionId,
                Summary = summary,
                Changes = [],
            },
            cancellationToken);

        return await CompletePersistedDiffAsync(scope, persisted, [], cancellationToken);
    }

    private async Task<AzureInventoryDiffComputeResult> CompletePersistedDiffAsync(
        ScopeContext scope,
        AzureInventoryDiffPersistResult persisted,
        IReadOnlyList<AzureInventoryChangeRecord> computedChanges,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<AzureInventoryChangeRecord> changes = persisted.WasExisting
            ? await diffRepository.ListChangesByDiffIdAsync(scope, persisted.DiffId, cancellationToken)
            : computedChanges;

        return new AzureInventoryDiffComputeResult
        {
            Succeeded = true,
            WasExisting = persisted.WasExisting,
            DiffId = persisted.DiffId,
            Summary = persisted.Summary,
            Changes = changes,
            ConsumerFanOutSucceeded = await NotifyDiffConsumersAsync(persisted.Summary, changes, cancellationToken),
        };
    }

    private static AzureInventoryDiffSummaryRecord BuildSummary(
        Guid diffId,
        IReadOnlyList<AzureInventoryChangeRecord> changes,
        Guid snapshotAId,
        Guid snapshotBId,
        string? subscriptionId)
    {
        return new AzureInventoryDiffSummaryRecord
        {
            DiffId = diffId,
            SnapshotAId = snapshotAId,
            SnapshotBId = snapshotBId,
            SubscriptionId = subscriptionId,
            TotalChanges = changes.Count,
            ResourceAddedCount = changes.Count(c => c.ChangeType == AzureInventoryChangeType.ResourceAdded),
            ResourceRemovedCount = changes.Count(c => c.ChangeType == AzureInventoryChangeType.ResourceRemoved),
            ResourceModifiedCount = changes.Count(c => c.ChangeType == AzureInventoryChangeType.ResourceModified),
            NetworkExposureChangeCount = changes.Count(c => c.ChangeType == AzureInventoryChangeType.NetworkExposureChanged),
            PermissionChangeCount = changes.Count(c => c.ChangeType == AzureInventoryChangeType.PermissionChanged),
            LoggingRegressionCount = changes.Count(c =>
                c.ChangeType == AzureInventoryChangeType.LoggingChanged
                && AzureInventoryDiffHeuristics.IsLoggingRegression(c.Property ?? string.Empty, c.OldValue, c.NewValue)),
            NewPrivateEndpointCount = changes.Count(c =>
                c.ChangeType == AzureInventoryChangeType.RelationshipAdded
                && string.Equals(c.Property, "privateEndpoint", StringComparison.OrdinalIgnoreCase)),
            RelationshipRemovedCount = changes.Count(c => c.ChangeType == AzureInventoryChangeType.RelationshipRemoved),
            CreatedUtc = TimeProvider.System.UtcNowDateTime(),
        };
    }
}
