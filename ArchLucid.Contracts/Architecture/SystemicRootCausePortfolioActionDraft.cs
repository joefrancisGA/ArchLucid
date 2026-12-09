using System.ComponentModel.DataAnnotations;

using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.Architecture;

public sealed class SystemicRootCausePortfolioActionDraft
{
    [Required]
    public string ProposalKey
    {
        get;
        set;
    } = string.Empty;

    /// <summary>Matches <see cref="RemediationCausalLayerKind" /> and portfolio <c>ActionKind</c> hints.</summary>
    [Required]
    public string ActionKind
    {
        get;
        set;
    } = string.Empty;

    public string? LinkedLayerOptionId
    {
        get;
        set;
    }

    public string? TargetCloudResourceId
    {
        get;
        set;
    }

    private List<string> operationalFindingIds = [];

    public List<string> OperationalFindingIds
    {
        get => operationalFindingIds;
        set => operationalFindingIds = ContractCollectionDefaults.Coalesce(value);
    }

    private List<PortfolioProposalEvidenceRef> evidence = [];

    public List<PortfolioProposalEvidenceRef> Evidence
    {
        get => evidence;
        set => evidence = ContractCollectionDefaults.Coalesce(value);
    }

    private List<string> bindingGaps = [];

    public List<string> BindingGaps
    {
        get => bindingGaps;
        set => bindingGaps = ContractCollectionDefaults.Coalesce(value);
    }

    private List<string> resolvedPortfolioActionIds = [];

    /// <summary>Stable graph action ids when pattern matches resolve (FND-143 slice 4).</summary>
    public List<string> ResolvedPortfolioActionIds
    {
        get => resolvedPortfolioActionIds;
        set => resolvedPortfolioActionIds = ContractCollectionDefaults.Coalesce(value);
    }
}