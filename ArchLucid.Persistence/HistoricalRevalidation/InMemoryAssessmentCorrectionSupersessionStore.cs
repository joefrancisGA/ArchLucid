using System.Collections.Concurrent;

using ArchLucid.Core.Analysis.HistoricalRevalidation;
using ArchLucid.Core.Persistence.ApplicationPorts.HistoricalRevalidation;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;

namespace ArchLucid.Persistence.HistoricalRevalidation;

/// <summary>Dev/in-memory supersession history for read-side status only (FND-110).</summary>
public sealed class InMemoryAssessmentCorrectionSupersessionStore : IAssessmentCorrectionSupersessionStore
{
    private readonly ConcurrentDictionary<RowKey, RowEntry> rows = new();

    public Task<IReadOnlyList<AssessmentCorrectionSupersession>> ReadForOriginalAssessmentAsync(
        ProjectScopeKey scope,
        Guid originalAssessmentId,
        CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<AssessmentCorrectionSupersession>>(rows.Values
            .Where(entry => entry.Scope == scope && entry.Row.OriginalAssessmentId == originalAssessmentId)
            .OrderBy(entry => entry.Row.RecordedAtUtc)
            .ThenBy(entry => entry.Row.SupersessionId)
            .Select(entry => entry.Row)
            .ToArray());

    public Task<AssessmentCorrectionSupersessionAppendOutcome> AppendAsync(
        ProjectScopeKey scope,
        AssessmentCorrectionSupersession row,
        IArchLucidUnitOfWork transaction,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(transaction);
        RowKey key = new(scope, row.SupersessionId);

        if (rows.TryGetValue(key, out RowEntry existing))
        {
            return Task.FromResult(RowsEqual(existing.Row, row)
                ? AssessmentCorrectionSupersessionAppendOutcome.Existing
                : AssessmentCorrectionSupersessionAppendOutcome.Conflict);
        }

        rows[key] = new RowEntry(scope, row);
        return Task.FromResult(AssessmentCorrectionSupersessionAppendOutcome.Created);
    }

    private static bool RowsEqual(AssessmentCorrectionSupersession left, AssessmentCorrectionSupersession right) =>
        left.SupersessionId == right.SupersessionId
        && left.OriginalAssessmentId == right.OriginalAssessmentId
        && left.CorrectedAssessmentId == right.CorrectedAssessmentId
        && string.Equals(left.OriginalDescriptorSha256, right.OriginalDescriptorSha256, StringComparison.Ordinal)
        && string.Equals(left.CorrectedOutputSha256, right.CorrectedOutputSha256, StringComparison.Ordinal)
        && left.InvestigationState == right.InvestigationState;

    private readonly record struct RowKey(ProjectScopeKey Scope, Guid SupersessionId);

    private readonly record struct RowEntry(ProjectScopeKey Scope, AssessmentCorrectionSupersession Row);
}