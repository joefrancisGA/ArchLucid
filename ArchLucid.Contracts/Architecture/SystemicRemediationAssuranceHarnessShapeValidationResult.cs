using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.Architecture;

public sealed class SystemicRemediationAssuranceHarnessShapeValidationResult
{
    public bool IsValid
    {
        get;
        set;
    }

    private List<string> violations = [];

    public List<string> Violations
    {
        get => violations;
        set => violations = ContractCollectionDefaults.Coalesce(value);
    }

    public bool PromotionAuthorized
    {
        get;
        set;
    }
}