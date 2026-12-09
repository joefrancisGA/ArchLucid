using System.ComponentModel.DataAnnotations;

using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.Architecture;

/// <summary>Evidence-bound check at a specific deployment or symptom property (FND-142).</summary>
public sealed class SystemicRootCauseCausalVerificationMarker
{
    [Required]
    public string MarkerId
    {
        get;
        set;
    } = string.Empty;

    /// <summary>Stable property key (for example <c>deployment.moduleAddressUniformity</c>).</summary>
    [Required]
    public string PropertyKey
    {
        get;
        set;
    } = string.Empty;

    /// <summary>Use <see cref="SystemicRootCauseCausalVerificationStatus" /> values.</summary>
    [Required]
    public string Status
    {
        get;
        set;
    } = SystemicRootCauseCausalVerificationStatus.Inconclusive;

    [Required]
    public string Rationale
    {
        get;
        set;
    } = string.Empty;

    private List<string> evidenceEdgeIds = [];

    public List<string> EvidenceEdgeIds
    {
        get => evidenceEdgeIds;
        set => evidenceEdgeIds = ContractCollectionDefaults.Coalesce(value);
    }
}