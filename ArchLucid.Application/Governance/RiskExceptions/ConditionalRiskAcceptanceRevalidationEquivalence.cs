namespace ArchLucid.Application.Governance;

/// <summary>Skips widening when inventory diff has no material keys (FND-140 equivalent-recomputation path).</summary>
internal static class ConditionalRiskAcceptanceRevalidationEquivalence
{
    internal static bool IsNonMaterialChange(ConditionalRiskAcceptanceRevalidationSelector.ChangeSet changes)
    {
        ArgumentNullException.ThrowIfNull(changes);

        if (changes.IncompleteLineage)
            return false;

        if (changes.TouchedFindings.Count > 0
            || changes.TouchedControls.Count > 0
            || changes.TouchedResources.Count > 0
            || changes.TouchedSurfaceTokens.Count > 0
            || (changes.ConfirmedResourceReplacements?.Count ?? 0) > 0)
            return false;

        if (changes.CurrentPolicyRevision is not null)
            return false;

        return true;
    }
}