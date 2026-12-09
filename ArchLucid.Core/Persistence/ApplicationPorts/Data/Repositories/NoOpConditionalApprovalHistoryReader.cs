using ArchLucid.Core.Scoping;

namespace ArchLucid.Persistence.Data.Repositories;

/// <summary>Hosts without SQL conditional-approval history (e.g. in-memory storage).</summary>
public sealed class NoOpConditionalApprovalHistoryReader : IRiskExceptionConditionalApprovalReader
{
    public static NoOpConditionalApprovalHistoryReader Instance { get; } = new();

    public Task<ConditionalApprovalHistoryRead> ReadLatestAsync(
        ProjectScopeKey scope,
        Guid riskExceptionId,
        string findingId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _ = scope;
        _ = riskExceptionId;
        _ = findingId;

        return Task.FromResult(new ConditionalApprovalHistoryRead(ConditionalApprovalHistoryStatus.NotFound));
    }
}