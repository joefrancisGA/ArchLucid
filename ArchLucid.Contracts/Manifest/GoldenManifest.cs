using System.ComponentModel.DataAnnotations;

using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.Manifest;

/// <summary>
///     The authoritative resolved architecture manifest produced by a committed run.
///     Contains all services, datastores, relationships, governance metadata, and versioning
///     information that describe the target architecture state.
/// </summary>
public sealed class GoldenManifest
{
    /// <summary>Identifier of the run that produced this manifest.</summary>
    [Required]
    public string RunId
    {
        get;
        set;
    } = string.Empty;

    /// <summary>Name of the system described by this architecture manifest.</summary>
    [Required]
    public string SystemName
    {
        get;
        set;
    } = string.Empty;

    private List<ManifestService> services = [];

    /// <summary>All resolved services included in the target architecture.</summary>
    [Required]
    public List<ManifestService> Services
    {
        get => services;
        set => services = ContractCollectionDefaults.Coalesce(value);
    }

    private List<ManifestDatastore> datastores = [];

    /// <summary>All resolved datastores included in the target architecture.</summary>
    [Required]
    public List<ManifestDatastore> Datastores
    {
        get => datastores;
        set => datastores = ContractCollectionDefaults.Coalesce(value);
    }

    private List<ManifestRelationship> relationships = [];

    /// <summary>All resolved inter-service and service-to-datastore relationships.</summary>
    [Required]
    public List<ManifestRelationship> Relationships
    {
        get => relationships;
        set => relationships = ContractCollectionDefaults.Coalesce(value);
    }

    private ManifestGovernance governance = new();

    /// <summary>
    ///     Governance metadata for this manifest including compliance tags, policy
    ///     constraints, required controls, and risk classification.
    /// </summary>
    [Required]
    public ManifestGovernance Governance
    {
        get => governance;
        set => governance = value ?? new ManifestGovernance();
    }

    private ManifestMetadata metadata = new();

    /// <summary>
    ///     Version, schema, and provenance metadata for this manifest snapshot.
    /// </summary>
    [Required]
    public ManifestMetadata Metadata
    {
        get => metadata;
        set => metadata = value ?? new ManifestMetadata();
    }

    /// <summary>Semantic diagram overlay: actors, trust, requirements, and decisions (TB-2351).</summary>
    private ManifestDiagramSemanticOverlay diagramSemantics = new();

    public ManifestDiagramSemanticOverlay DiagramSemantics
    {
        get => diagramSemantics;
        set => diagramSemantics = value ?? new ManifestDiagramSemanticOverlay();
    }
}
