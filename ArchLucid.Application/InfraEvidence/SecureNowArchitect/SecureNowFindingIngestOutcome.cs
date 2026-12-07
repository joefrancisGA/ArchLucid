using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

/// <summary>Shared honesty for SecureNow engines that persist paths then ingest findings.</summary>
internal static class SecureNowFindingIngestOutcome
{
    public static bool IsBatchSucceeded(OperationalSecurityFindingBatchIngestResult ingestResult)
    {
        ArgumentNullException.ThrowIfNull(ingestResult);

        return ingestResult.FailedCount == 0;
    }

    public static string? PartialFailureMessage(OperationalSecurityFindingBatchIngestResult ingestResult)
    {
        ArgumentNullException.ThrowIfNull(ingestResult);

        if (ingestResult.FailedCount == 0)
            return null;

        return $"Finding ingest failed for {ingestResult.FailedCount} item(s).";
    }
}
