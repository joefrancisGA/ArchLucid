using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Governance;

/// <summary>FND-136 trusted publisher notifies FND-137 after append-only conditional approval history is durably recorded.</summary>
public interface IRiskExceptionConditionalApprovalRecordedListener
{
    Task NotifyRecordedAsync(
        ProjectScopeKey scope,
        Guid riskExceptionId,
        string findingId,
        CancellationToken cancellationToken = default);
}