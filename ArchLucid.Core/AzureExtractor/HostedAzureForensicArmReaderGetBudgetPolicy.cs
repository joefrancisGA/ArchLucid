namespace ArchLucid.Core.AzureExtractor;

/// <summary>
///     Reader GET budgets for forensic ARM document capture (inventory FND-194).
/// </summary>
public static class HostedAzureForensicArmReaderGetBudgetPolicy
{
    public const int MaxReaderGetAttemptsPerCollection = 2_000;

    public const int MaxReaderGetAttemptsPerSubscription = 500;
}