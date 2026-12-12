namespace ArchLucid.Core.InfraEvidence;

public readonly struct AzureInventoryControlToDataConversionResult
{
    public static AzureInventoryControlToDataConversionResult None =>
        new() { Permission = AzureInventoryDerivedDataPlanePermission.None, InferenceQualifier = null };

    public AzureInventoryDerivedDataPlanePermission Permission
    {
        get;
        init;
    }

    public string? InferenceQualifier
    {
        get;
        init;
    }

    public bool HasPermission =>
        Permission is not AzureInventoryDerivedDataPlanePermission.None;
}