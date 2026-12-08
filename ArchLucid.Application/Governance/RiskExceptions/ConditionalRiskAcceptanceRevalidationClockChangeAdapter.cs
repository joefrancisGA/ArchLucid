namespace ArchLucid.Application.Governance;

internal static class ConditionalRiskAcceptanceRevalidationClockChangeAdapter
{
    internal static ConditionalRiskAcceptanceRevalidationSelector.ChangeSet FromClockCheckpoint(
        int atTickUtc,
        string? currentPolicyRevision = null,
        bool incompleteLineage = false) =>
        new(
            TouchedFindings: [],
            TouchedControls: [],
            TouchedResources: [],
            TouchedSurfaceTokens: [],
            CurrentPolicyRevision: currentPolicyRevision,
            AtTick: atTickUtc,
            IncompleteLineage: incompleteLineage);
}