using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.Architecture;

public sealed class SystemicRootCausePortfolioPrerequisiteReceipt
{
    public DateTimeOffset ObservedAt
    {
        get;
        set;
    }

    public DateTimeOffset ExpiresAt
    {
        get;
        set;
    }

    private List<SystemicRootCausePortfolioPrerequisiteCheck> checks = [];

    public List<SystemicRootCausePortfolioPrerequisiteCheck> Checks
    {
        get => checks;
        set => checks = ContractCollectionDefaults.Coalesce(value);
    }
}