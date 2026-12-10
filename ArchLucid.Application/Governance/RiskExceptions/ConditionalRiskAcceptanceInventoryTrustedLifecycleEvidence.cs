using ArchLucid.Core.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.Governance;

internal static class ConditionalRiskAcceptanceInventoryTrustedLifecycleEvidence
{
    internal static IReadOnlyList<string> CollectConfirmedDeleteRecreateResourceIds(
        IReadOnlyList<AzureInventoryChangeRecord> changes)
    {
        ArgumentNullException.ThrowIfNull(changes);

        if (changes.Count == 0)
            return [];

        HashSet<string> resourceIds = new(StringComparer.OrdinalIgnoreCase);

        foreach (AzureInventoryChangeRecord change in changes)
        {
            if (!IsConfirmedDeleteRecreate(change))
                continue;

            if (change.CloudResourceId is not { } cloudResourceId || cloudResourceId == Guid.Empty)
                continue;

            resourceIds.Add(cloudResourceId.ToString("D"));
        }

        return resourceIds.OrderBy(static value => value, StringComparer.OrdinalIgnoreCase).ToArray();
    }

    private static bool IsConfirmedDeleteRecreate(AzureInventoryChangeRecord change)
    {
        if (string.IsNullOrWhiteSpace(change.Property)
            || !string.Equals(
                change.Property.Trim(),
                AzureInventoryTrustedLifecyclePropertyKeys.ConfirmedDeleteRecreate,
                StringComparison.Ordinal))
        {
            return false;
        }

        if (!IsTrustedProvenance(change.ProvenanceKind))
            return false;

        if (string.IsNullOrWhiteSpace(change.EvidenceReference))
            return false;

        return string.Equals(change.NewValue?.Trim(), "true", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsTrustedProvenance(ProvenanceKind provenanceKind) =>
        provenanceKind is ProvenanceKind.ObservedFact or ProvenanceKind.DerivedFact;
}