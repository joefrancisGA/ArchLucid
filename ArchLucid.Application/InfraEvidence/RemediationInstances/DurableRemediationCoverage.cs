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
    internal sealed record InstanceProgress(Target Target, Status Stage, IReadOnlyList<string> TimelineAdvisoryGaps);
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
            {
                return new InstanceProgress(target, Status.Unknown, []);
            }

            DeploymentReceipt[] deploymentsForTarget = deployments
                .Where(d => d is not null && d.Scope == scope && d.Target == target && d.DeploymentId != Guid.Empty
                    && d.DeployedUtc.Offset == TimeSpan.Zero && d.DeployedUtc <= nowUtc)
                .ToArray();

            DeploymentReceipt[] matchingRevision = deploymentsForTarget
                .Where(d => string.Equals(d.SourceRevision, correction!.SourceRevision, StringComparison.Ordinal))
                .OrderByDescending(d => d.DeployedUtc)
                .ToArray();

            List<string> gaps = [];

            if (matchingRevision.Length == 0)
            {
                gaps.Add("deployment_missing_for_source_revision");
                return new InstanceProgress(target, Status.SourceCorrected, gaps);
            }

            if (matchingRevision.Length > 1)
            {
                gaps.Add("ambiguous_deployment_generation");
                return new InstanceProgress(target, Status.SourceCorrected, gaps);
            }

            DeploymentReceipt deployment = matchingRevision[0];

            if (deploymentsForTarget.Any(d => !string.Equals(d.SourceRevision, correction!.SourceRevision, StringComparison.Ordinal)
                    && d.DeployedUtc > deployment.DeployedUtc))
            {
                gaps.Add("recurrence_superseding_deployment");
            }

            ObservationReceipt[] matchingRuntime = observations
                .Where(o => o is not null && o.Scope == scope && o.Target == target
                    && o.DeploymentId == deployment.DeploymentId)
                .Take(2)
                .ToArray();

            if (matchingRuntime.Length > 1)
            {
                gaps.Add("ambiguous_runtime_observation");
                return new InstanceProgress(target, Status.Deployed, gaps);
            }

            bool verified = matchingRuntime.Length == 1 && matchingRuntime[0] is var seen && seen.ControlEffective
                && seen.EvidenceId != Guid.Empty && seen.ObservedUtc.Offset == TimeSpan.Zero
                && seen.ExpiresUtc.Offset == TimeSpan.Zero && seen.ObservedUtc >= deployment.DeployedUtc
                && seen.ObservedUtc <= nowUtc && nowUtc < seen.ExpiresUtc
                && gaps.Count == 0;

            return new InstanceProgress(target, verified ? Status.Verified : Status.Deployed, gaps);
        }).ToArray();
        return new(Array.AsReadOnly(staged), staged.All(row => row.Stage == Status.Verified));
    }
}
