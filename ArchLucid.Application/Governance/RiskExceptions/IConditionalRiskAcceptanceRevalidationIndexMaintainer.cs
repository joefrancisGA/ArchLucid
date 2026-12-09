using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Governance;

/// <summary>Incremental FND-137 index refresh after a recorded conditional approval (FND-136 publisher calls this).</summary>
public interface IConditionalRiskAcceptanceRevalidationIndexMaintainer
{
    Task RefreshRecordedBasisAsync(
        ProjectScopeKey scope,
        Guid riskExceptionId,
        string findingId,
        CancellationToken cancellationToken = default);

    Task RemoveRiskExceptionAsync(
        ProjectScopeKey scope,
        Guid riskExceptionId,
        CancellationToken cancellationToken = default);
}