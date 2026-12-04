using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.InfraEvidence.RemediationInstances;

/// <summary>Read-only projection of independently established milestones, not a remediation state transition.</summary>
internal static class DurableRemediationCoverage
{
    internal enum Status { Unknown, SourceCorrected, Deployed, Verified }
    internal sealed record Target(Guid InstanceId, Guid ResourceId);
    internal sealed record SourceReceipt(ProjectScopeKey Scope, string SourceRevision, Guid EvidenceId);
    internal sealed record DeploymentReceipt(ProjectScopeKey Scope, Target Target, string SourceRevision,
        Guid DeploymentId, DateTimeOffset DeployedUtc);
    internal sealed record ObservationReceipt(ProjectScopeKey Scope, Target Target, Guid DeploymentId,
        DateTimeOffset ObservedUtc, DateTimeOffset ExpiresUtc, Guid EvidenceId, bool ControlEffective);
    internal sealed record InstanceProgress(Target Target, Status Stage);
    internal sealed record Report(IReadOnlyList<InstanceProgress> Instances, bool AllVerified);

    internal static Report Evaluate(ProjectScopeKey scope, SourceReceipt? correction, IReadOnlyList<Target> affected,
        IReadOnlyList<DeploymentReceipt> deployments, IReadOnlyList<ObservationReceipt> observations, DateTimeOffset nowUtc)
    {
        if (affected.Count is < 1 or > 128 || deployments.Count > 128 || observations.Count > 128
            || affected.Any(t => t is null || t.InstanceId == Guid.Empty || t.ResourceId == Guid.Empty)
            || affected.Select(t => t.InstanceId).Distinct().Count() != affected.Count || nowUtc.Offset != TimeSpan.Zero)
            throw new ArgumentException("A bounded, uniquely identified instance set in UTC is required.");

        bool sourceCorrected = correction is { EvidenceId: var evidenceId, SourceRevision: { Length: > 0 and <= 128 } revision }
            && evidenceId != Guid.Empty && correction.Scope == scope && !string.IsNullOrWhiteSpace(revision);

        var staged = affected.Select(target =>
        {
            if (!sourceCorrected)
                return new InstanceProgress(target, Status.Unknown);
            var matchedDeployments = deployments.Where(d => d is not null && d.Scope == scope && d.Target == target
                && d.DeploymentId != Guid.Empty
                && d.DeployedUtc.Offset == TimeSpan.Zero && d.DeployedUtc <= nowUtc).Take(2).ToArray();
            if (matchedDeployments.Length != 1 || matchedDeployments[0].SourceRevision != correction!.SourceRevision)
                return new InstanceProgress(target, Status.SourceCorrected);

            var deployment = matchedDeployments[0];
            var matchingRuntime = observations.Where(o => o is not null && o.Scope == scope && o.Target == target
                && o.DeploymentId == deployment.DeploymentId).Take(2).ToArray();
            bool verified = matchingRuntime.Length == 1 && matchingRuntime[0] is var seen && seen.ControlEffective
                && seen.EvidenceId != Guid.Empty && seen.ObservedUtc.Offset == TimeSpan.Zero
                && seen.ExpiresUtc.Offset == TimeSpan.Zero && seen.ObservedUtc >= deployment.DeployedUtc
                && seen.ObservedUtc <= nowUtc && nowUtc < seen.ExpiresUtc;
            return new InstanceProgress(target, verified ? Status.Verified : Status.Deployed);
        }).ToArray();
        return new(Array.AsReadOnly(staged), staged.All(row => row.Stage == Status.Verified));
    }
}
