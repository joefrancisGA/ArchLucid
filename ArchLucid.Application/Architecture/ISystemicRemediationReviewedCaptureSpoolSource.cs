using ArchLucid.Contracts.Architecture;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Architecture;

/// <summary>Read-only custodian-signed systemic capture sidecar (administrator spool).</summary>
public interface ISystemicRemediationReviewedCaptureSpoolSource
{
    Task<SystemicRemediationReviewedCaptureAttachment?> TryReadForRunAsync(
        ProjectScopeKey scope,
        string runId,
        CancellationToken cancellationToken = default);
}

public sealed class NullSystemicRemediationReviewedCaptureSpoolSource : ISystemicRemediationReviewedCaptureSpoolSource
{
    public Task<SystemicRemediationReviewedCaptureAttachment?> TryReadForRunAsync(
        ProjectScopeKey scope,
        string runId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<SystemicRemediationReviewedCaptureAttachment?>(null);
}