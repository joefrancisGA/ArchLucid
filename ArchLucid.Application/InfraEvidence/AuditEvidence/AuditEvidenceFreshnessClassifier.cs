using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.AuditEvidence;

public static class AuditEvidenceFreshnessClassifier
{
    public static AuditEvidenceFreshnessStatus Classify(
        DateTime? collectedUtc,
        DateTime referenceUtc,
        AuditEvidenceFreshnessPolicy policy)
    {
        ArgumentNullException.ThrowIfNull(policy);

        if (collectedUtc is null)
            return AuditEvidenceFreshnessStatus.Unknown;

        double ageDays = (NormalizeUtcTimestamp(referenceUtc) - NormalizeUtcTimestamp(collectedUtc.Value)).TotalDays;

        if (ageDays < 0)
            ageDays = 0;

        if (!policy.IsParseable)
            return AuditEvidenceFreshnessStatus.Unknown;

        if (ageDays <= 1)
            return AuditEvidenceFreshnessStatus.Current;

        if (ageDays <= policy.FreshDays * 0.75)
            return AuditEvidenceFreshnessStatus.Fresh;

        if (ageDays <= policy.StaleDays)
            return AuditEvidenceFreshnessStatus.Aging;

        if (ageDays <= policy.ExpireDays)
            return AuditEvidenceFreshnessStatus.Stale;

        return AuditEvidenceFreshnessStatus.Expired;
    }

    // SQL datetime2 carries UTC ticks for these fields but does not preserve DateTime.Kind.
    internal static DateTime NormalizeUtcTimestamp(DateTime value) => value.Kind switch
    {
        DateTimeKind.Unspecified => DateTime.SpecifyKind(value, DateTimeKind.Utc),
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => value,
    };
}
