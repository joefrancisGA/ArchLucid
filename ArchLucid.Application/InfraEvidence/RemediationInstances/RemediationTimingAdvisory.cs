using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.RemediationInstances;

/// <summary>Read-only advice from exact instance evidence. This does not authorize a change.</summary>
public sealed record RemediationTimingAdvisory(
    string Recommendation, string Window, string Rollback, bool TimingAndRollbackReady);

/// <summary>Read only after the remediation instance and its frozen target and pattern are resolved in scope.</summary>
public interface IRemediationTimingAdvisoryReader
{
    Task<RemediationTimingAdvisory?> ReadAsync(ProjectScopeKey project, Guid instanceId, Guid targetId,
        Guid patternVersionId, string recommendation, CancellationToken cancellationToken);

    Task<RemediationTimingAdvisory> ReadForPlanAsync(ProjectScopeKey project, RemediationInstanceRecord instance,
        CancellationToken cancellationToken);
}
