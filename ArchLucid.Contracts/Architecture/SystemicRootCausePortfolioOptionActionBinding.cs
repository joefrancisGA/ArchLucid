using System.ComponentModel.DataAnnotations;

using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.Architecture;

public sealed class SystemicRootCausePortfolioOptionActionBinding
{
    [Required]
    public string LayerOptionId
    {
        get;
        set;
    } = string.Empty;

    private List<string> portfolioActionIds = [];

    [Required]
    public List<string> PortfolioActionIds
    {
        get => portfolioActionIds;
        set => portfolioActionIds = ContractCollectionDefaults.Coalesce(value);
    }
}