using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Persistence.Context;

namespace ArchLucid.ContextIngestion.Models;

public class NormalizedContextBatch
{
    public List<CanonicalObject> CanonicalObjects
    {
        get;
        set;
    } = [];

    /// <summary>Non-fatal issues during normalization (e.g. unsupported document content type).</summary>
    public List<string> Warnings
    {
        get;
        set;
    } = [];

    /// <summary>FND-141 deployment provenance graphs built during normalization (e.g. terraform-show-json).</summary>
    public List<DeploymentConfigurationProvenanceGraph> DeploymentProvenanceGraphs
    {
        get;
        set;
    } = [];
}
