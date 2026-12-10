using ArchLucid.Application.OperationalDependencies;

namespace ArchLucid.Application.Governance;

/// <summary>Per-request inventory materialize context for FND-083 graph expansion during FND-137 selection.</summary>
public sealed class ConditionalRiskAcceptanceRevalidationInventoryContext
{
    public OperationalDependencyGraph? InventoryGraph { get; set; }

    /// <summary>Cloud resource ids with trusted confirmed delete-and-recreate evidence from the latest inventory diff.</summary>
    public IReadOnlySet<string> ConfirmedResourceReplacements { get; set; } =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    internal void ClearInventoryMaterializeState()
    {
        InventoryGraph = null;
        ConfirmedResourceReplacements = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    }
}