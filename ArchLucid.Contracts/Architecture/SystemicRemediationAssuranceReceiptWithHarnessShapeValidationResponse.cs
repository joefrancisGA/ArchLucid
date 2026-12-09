namespace ArchLucid.Contracts.Architecture;

public sealed class SystemicRemediationAssuranceReceiptWithHarnessShapeValidationResponse
{
    public SystemicRemediationAssuranceReceiptResponse? Receipt
    {
        get;
        set;
    }

    public SystemicRemediationAssuranceHarnessShapeValidationResult? HarnessShapeValidation
    {
        get;
        set;
    }
}