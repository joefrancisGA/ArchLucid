using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Contracts.Architecture;

public sealed class SystemicRemediationReviewedCaptureAttachmentValidationResponse
{
    public bool IsValid
    {
        get;
        set;
    }

    private List<string> failureReasons = [];

    public List<string> FailureReasons
    {
        get => failureReasons;
        set => failureReasons = ContractCollectionDefaults.Coalesce(value);
    }

    public bool AuthorizesExecution
    {
        get;
        set;
    }
}