using ArchLucid.Core.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>FND-153 — map stored attack-path search coverage rows to attacker trace withholding.</summary>
public static class AttackerSecurityStateSnapshotSearchCoverage
{
    public static bool IndicatesIncompleteLocalView(IReadOnlyList<SecurityEvidencePathSearchCoverageRecord> rows)
    {
        if (rows.Count == 0)
        {
            return false;
        }

        foreach (SecurityEvidencePathSearchCoverageRecord row in rows)
        {
            if (IndicatesIncompleteLocalView(row))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IndicatesIncompleteLocalView(SecurityEvidencePathSearchCoverageRecord row)
    {
        if (row.LimitKind == SecurityEvidencePathSearchLimitKind.IncompleteIdentityEvidence)
        {
            return true;
        }

        if (row.LimitValue <= 0)
        {
            return false;
        }

        return row.PathsEmitted >= row.LimitValue;
    }
}