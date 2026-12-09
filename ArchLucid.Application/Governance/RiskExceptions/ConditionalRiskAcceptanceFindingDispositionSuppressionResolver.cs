using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Governance.ConditionalRiskAcceptance;
using ArchLucid.Core.Persistence.ApplicationPorts.Governance;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;

namespace ArchLucid.Application.Governance;

/// <summary>
/// Resolves whether durable lifecycle snapshots suppress governance disposition pressure for a finding.
/// </summary>
public sealed class ConditionalRiskAcceptanceFindingDispositionSuppressionResolver(
    IRiskExceptionRepository riskExceptionRepository,
    IConditionalRiskAcceptanceLifecycleStore lifecycleStore,
    TimeProvider timeProvider)
{
    public async Task<ConditionalRiskAcceptanceFindingSuppressionState> ResolveAsync(
        ProjectScopeKey scope,
        string findingId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);

        if (string.IsNullOrWhiteSpace(findingId))
            return ConditionalRiskAcceptanceFindingSuppressionState.None;

        string normalizedFindingId = findingId.Trim();
        DateTimeOffset asOfUtc = timeProvider.GetUtcNow();

        RiskExceptionRecord? activeWaiver = await riskExceptionRepository.GetActiveForScopeFindingAsync(
            scope.TenantId,
            scope.WorkspaceId,
            scope.ProjectId,
            normalizedFindingId,
            asOfUtc,
            cancellationToken);

        if (activeWaiver is null)
            return ConditionalRiskAcceptanceFindingSuppressionState.None;

        ConditionalRiskAcceptanceLifecycleSnapshot? snapshot =
            await lifecycleStore.ReadSnapshotAsync(scope, activeWaiver.RiskExceptionId, cancellationToken);

        if (snapshot is null || !snapshot.FindingSuppressed)
            return ConditionalRiskAcceptanceFindingSuppressionState.None;

        return new ConditionalRiskAcceptanceFindingSuppressionState(
            true,
            activeWaiver.RiskExceptionId,
            snapshot.Outcome);
    }

    public async Task<HashSet<string>> ResolveSuppressedFindingIdsAsync(
        ProjectScopeKey scope,
        IEnumerable<string> findingIds,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(findingIds);

        HashSet<string> suppressed = new(StringComparer.OrdinalIgnoreCase);

        foreach (string findingId in findingIds)
        {
            if (string.IsNullOrWhiteSpace(findingId))
                continue;

            ConditionalRiskAcceptanceFindingSuppressionState state =
                await ResolveAsync(scope, findingId, cancellationToken);

            if (state.IsSuppressed)
                suppressed.Add(findingId.Trim());
        }

        return suppressed;
    }
}