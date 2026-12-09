using ArchLucid.Core.Governance.ConditionalRiskAcceptance;
using ArchLucid.Core.Persistence.ApplicationPorts.Governance;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Governance;

public sealed class ConditionalRiskAcceptanceLifecycleReadService(
    IConditionalRiskAcceptanceLifecycleStore lifecycleStore,
    IScopeContextProvider scopes)
{
    public async Task<ConditionalRiskAcceptanceLifecycleProjection.View> GetForRiskExceptionAsync(
        Guid riskExceptionId,
        string findingId,
        CancellationToken cancellationToken = default)
    {
        if (riskExceptionId == Guid.Empty)
            throw new ArgumentException("Risk exception id is required.", nameof(riskExceptionId));

        if (string.IsNullOrWhiteSpace(findingId))
            throw new ArgumentException("Finding id is required.", nameof(findingId));

        ScopeContext scope = scopes.GetCurrentScope();
        ProjectScopeKey projectScope = ProjectScopeKey.From(scope);

        ConditionalRiskAcceptanceLifecycleSnapshot? snapshot =
            await lifecycleStore.ReadSnapshotAsync(projectScope, riskExceptionId, cancellationToken);

        IReadOnlyList<ConditionalRiskAcceptanceReconsiderationEpisode> episodes =
            await lifecycleStore.ListEpisodesForRiskExceptionAsync(projectScope, riskExceptionId, cancellationToken);

        return ConditionalRiskAcceptanceLifecycleProjection.Project(
            riskExceptionId,
            findingId.Trim(),
            snapshot,
            episodes);
    }
}