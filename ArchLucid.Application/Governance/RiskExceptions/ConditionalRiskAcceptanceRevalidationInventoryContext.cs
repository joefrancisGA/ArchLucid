using ArchLucid.Application.OperationalDependencies;

namespace ArchLucid.Application.Governance;

/// <summary>Per-request inventory materialize context for FND-083 graph expansion during FND-137 selection.</summary>
public sealed class ConditionalRiskAcceptanceRevalidationInventoryContext
{
    public OperationalDependencyGraph? InventoryGraph { get; set; }
}