namespace ArchLucid.Core.AzureExtractor;

/// <summary>Collection warnings for forensic ARM document capture (inventory FND-187).</summary>
public static class AzureInventoryForensicCompletenessWarningCodes
{
    public const string ReaderGetFailedPrefix = "forensic-arm-reader-get-failed:";

    public const string OmittedSizeCapPrefix = "forensic-arm-document-omitted-size-cap:";

    public const string ReaderGetBudgetExhausted = "forensic-arm-reader-get-budget-exhausted";

    public const string ReaderGetSubscriptionBudgetExhaustedPrefix =
        "forensic-arm-reader-get-subscription-budget-exhausted:";
}