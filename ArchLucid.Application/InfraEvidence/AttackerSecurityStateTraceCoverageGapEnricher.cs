using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>FND-153 — apply trace gap codes after projection (search coverage, shared across read surfaces).</summary>
public static class AttackerSecurityStateTraceCoverageGapEnricher
{
    public static void ApplySearchCoverageRows(
        AttackerSecurityStateTraceResponse trace,
        IReadOnlyList<SecurityEvidencePathSearchCoverageRecord> searchCoverageRows)
    {
        ArgumentNullException.ThrowIfNull(trace);
        ArgumentNullException.ThrowIfNull(searchCoverageRows);

        if (!AttackerSecurityStateSnapshotSearchCoverage.IndicatesIncompleteLocalView(searchCoverageRows))
        {
            return;
        }

        TryAddIncompleteLocalView(trace);
    }

    public static void TryAddIncompleteLocalView(AttackerSecurityStateTraceResponse trace)
    {
        ArgumentNullException.ThrowIfNull(trace);

        if (trace.TraceGaps.Any(static gap =>
                string.Equals(gap, AttackerSecurityStateTraceGapCodes.IncompleteLocalView, StringComparison.Ordinal)))
        {
            return;
        }

        trace.TraceGaps.Add(AttackerSecurityStateTraceGapCodes.IncompleteLocalView);
    }
}