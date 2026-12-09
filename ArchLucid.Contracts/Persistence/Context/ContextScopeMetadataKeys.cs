namespace ArchLucid.Contracts.Persistence.Context;

/// <summary>
///     Well-known <see cref="ContextSnapshot.SourceHashes" /> keys copied onto the knowledge-graph context node.
/// </summary>
public static class ContextScopeMetadataKeys
{
    public const string RequiredCapabilities = "archlucid:requiredCapabilities";

    public const string TopologyHints = "archlucid:topologyHints";

    public const string Constraints = "archlucid:constraints";

    public const string PriorTopologyCategories = "archlucid:priorTopologyCategories";

    public const string PriorRequirementNames = "archlucid:priorRequirementNames";

    public const string Assumptions = "archlucid:assumptions";

    public const string Actors = "archlucid:actors";

    public const string QualityAttribute = "archlucid:qualityAttribute";

    public const string FailureModeNote = "archlucid:failureModeNote";

    /// <summary>JSON array of <see cref="Architecture.DeploymentConfigurationProvenanceGraph" /> (FND-141).</summary>
    public const string DeploymentProvenanceGraphs = "archlucid:deploymentProvenanceGraphs";

    /// <summary>Inventory snapshot id used for advisory Terraform enrichment of deployment provenance (FND-141).</summary>
    public const string AdvisoryTerraformInventorySnapshotId = "archlucid:advisoryTerraformInventorySnapshotId";
}
