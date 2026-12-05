using ArchLucid.Core.Analysis.HistoricalRevalidation;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;

namespace ArchLucid.Core.Persistence.ApplicationPorts.HistoricalRevalidation;

public enum AssessmentCorrectionSupersessionAppendOutcome
{
    Created,
    Existing,
    Conflict,
}

/// <summary>Append-only supersession metadata per project scope (FND-110). Never updates prior rows.</summary>
public interface IAssessmentCorrectionSupersessionStore
{
    Task<IReadOnlyList<AssessmentCorrectionSupersession>> ReadForOriginalAssessmentAsync(
        ProjectScopeKey scope,
        Guid originalAssessmentId,
        CancellationToken cancellationToken);

    Task<AssessmentCorrectionSupersessionAppendOutcome> AppendAsync(
        ProjectScopeKey scope,
        AssessmentCorrectionSupersession row,
        IArchLucidUnitOfWork transaction,
        CancellationToken cancellationToken);
}