using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.Governance;

internal static class ConditionalRiskAcceptanceInventoryChangeAdapter
{
    internal static ConditionalRiskAcceptanceRevalidationSelector.ChangeSet FromInventoryDiff(
        AzureInventoryDiffComputeResult? diff,
        int atTickUtc,
        string? currentPolicyRevision)
    {
        if (diff is null || !diff.Succeeded || !diff.ConsumerFanOutSucceeded)
        {
            return new ConditionalRiskAcceptanceRevalidationSelector.ChangeSet(
                TouchedFindings: [],
                TouchedControls: [],
                TouchedResources: [],
                TouchedSurfaceTokens: [],
                CurrentPolicyRevision: currentPolicyRevision,
                AtTick: atTickUtc,
                IncompleteLineage: true);
        }

        IReadOnlyList<string> confirmedReplacements =
            ConditionalRiskAcceptanceInventoryTrustedLifecycleEvidence.CollectConfirmedDeleteRecreateResourceIds(
                diff.Changes);

        if (IsNonMaterialDiff(diff) && confirmedReplacements.Count == 0)
        {
            return new ConditionalRiskAcceptanceRevalidationSelector.ChangeSet(
                TouchedFindings: [],
                TouchedControls: [],
                TouchedResources: [],
                TouchedSurfaceTokens: [],
                CurrentPolicyRevision: currentPolicyRevision,
                AtTick: atTickUtc,
                IncompleteLineage: false);
        }

        HashSet<string> resources = new(StringComparer.OrdinalIgnoreCase);
        HashSet<string> surfaces = new(StringComparer.Ordinal);

        foreach (AzureInventoryChangeRecord change in diff.Changes)
        {
            if (change.CloudResourceId is { } resourceId && resourceId != Guid.Empty)
                resources.Add(resourceId.ToString("D"));

            if (!string.IsNullOrWhiteSpace(change.AzureResourceId))
                surfaces.Add(change.AzureResourceId.Trim());

            if (!string.IsNullOrWhiteSpace(change.Property))
                surfaces.Add(change.Property.Trim());
        }

        foreach (string replacement in confirmedReplacements)
            resources.Add(replacement);

        return new ConditionalRiskAcceptanceRevalidationSelector.ChangeSet(
            TouchedFindings: [],
            TouchedControls: [],
            TouchedResources: resources.OrderBy(static value => value, StringComparer.OrdinalIgnoreCase).ToArray(),
            TouchedSurfaceTokens: surfaces.OrderBy(static value => value, StringComparer.Ordinal).ToArray(),
            CurrentPolicyRevision: currentPolicyRevision,
            AtTick: atTickUtc,
            IncompleteLineage: false,
            ConfirmedResourceReplacements: confirmedReplacements);
    }

    private static bool IsNonMaterialDiff(AzureInventoryDiffComputeResult diff) =>
        diff.Changes.Count == 0;
}