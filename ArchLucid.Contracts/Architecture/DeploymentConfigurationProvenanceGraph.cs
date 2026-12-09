using System.ComponentModel.DataAnnotations;

using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.Architecture;

/// <summary>
///     Evidence-bound deployment and configuration provenance for one infrastructure declaration
///     (for example a pinned <c>terraform-show-json</c> state attachment). FND-141.
/// </summary>
public sealed class DeploymentConfigurationProvenanceGraph
{
    /// <summary>Declaration identifier that sourced this graph (for example request infrastructureDeclarations[].</summary>
    [Required]
    public string DeclarationId
    {
        get;
        set;
    } = string.Empty;

    /// <summary>Wire format (for example <c>terraform-show-json</c>).</summary>
    [Required]
    public string SourceFormat
    {
        get;
        set;
    } = string.Empty;

    private List<ArchitectureLinkageNode> nodes = [];

    public List<ArchitectureLinkageNode> Nodes
    {
        get => nodes;
        set => nodes = ContractCollectionDefaults.Coalesce(value);
    }

    private List<ArchitectureLinkageEdge> edges = [];

    public List<ArchitectureLinkageEdge> Edges
    {
        get => edges;
        set => edges = ContractCollectionDefaults.Coalesce(value);
    }

    /// <summary>Ambiguous or missing lineage called out explicitly (not silent omit).</summary>
    private List<string> lineageGaps = [];

    public List<string> LineageGaps
    {
        get => lineageGaps;
        set => lineageGaps = ContractCollectionDefaults.Coalesce(value);
    }
}