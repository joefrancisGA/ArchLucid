using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Governance;

/// <summary>
/// FND-136 trusted writer handoff: call after conditional approval history is durably persisted
/// (elevated SQL role or approved migration path — not ArchLucidApp runtime INSERT).
/// </summary>
public sealed class RiskExceptionConditionalApprovalRecordedPublisher(
    IRiskExceptionConditionalApprovalRecordedListener recordedListener)
{
    public Task PublishRecordedAsync(
        ProjectScopeKey scope,
        Guid riskExceptionId,
        string findingId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);

        if (string.IsNullOrWhiteSpace(findingId))
            throw new ArgumentException("Finding id is required.", nameof(findingId));

        return recordedListener.NotifyRecordedAsync(scope, riskExceptionId, findingId, cancellationToken);
    }
}