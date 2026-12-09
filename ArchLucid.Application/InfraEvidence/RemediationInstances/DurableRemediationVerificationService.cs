using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.InfraEvidence.RemediationInstances;

public interface IDurableRemediationVerificationService
{
    DurableRemediationVerificationResponse Evaluate(
        ProjectScopeKey scope,
        DurableRemediationVerificationRequest request,
        DateTimeOffset nowUtc);
}

public sealed class DurableRemediationVerificationService : IDurableRemediationVerificationService
{
    public DurableRemediationVerificationResponse Evaluate(
        ProjectScopeKey scope,
        DurableRemediationVerificationRequest request,
        DateTimeOffset nowUtc)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(request);

        if (nowUtc.Offset != TimeSpan.Zero)
        {
            nowUtc = nowUtc.ToUniversalTime();
        }

        DurableRemediationCoverage.SourceReceipt? source = null;

        if (!string.IsNullOrWhiteSpace(request.SourceRevision)
            && request.SourceEvidenceId is Guid sourceEvidenceId
            && sourceEvidenceId != Guid.Empty)
        {
            source = new DurableRemediationCoverage.SourceReceipt(scope, request.SourceRevision.Trim(), sourceEvidenceId);
        }

        List<DurableRemediationCoverage.Target> targets = request.Targets
            .Select(row => new DurableRemediationCoverage.Target(row.InstanceId, row.ResourceId))
            .ToList();

        List<DurableRemediationCoverage.DeploymentReceipt> deployments = request.Deployments
            .Select(row => new DurableRemediationCoverage.DeploymentReceipt(
                scope,
                new DurableRemediationCoverage.Target(row.InstanceId, row.ResourceId),
                row.SourceRevision,
                row.DeploymentId,
                ToUtcOffset(row.DeployedUtc)))
            .ToList();

        List<DurableRemediationCoverage.ObservationReceipt> observations = request.Observations
            .Select(row => new DurableRemediationCoverage.ObservationReceipt(
                scope,
                new DurableRemediationCoverage.Target(row.InstanceId, row.ResourceId),
                row.DeploymentId,
                ToUtcOffset(row.ObservedUtc),
                ToUtcOffset(row.ExpiresUtc),
                row.EvidenceId,
                row.ControlEffective))
            .ToList();

        DurableRemediationCoverage.Report report = DurableRemediationCoverage.Evaluate(
            scope,
            source,
            targets,
            deployments,
            observations,
            nowUtc);

        return new DurableRemediationVerificationResponse
        {
            Instances = report.Instances.Select(Map).ToList(),
            AllInstancesVerified = report.AllVerified,
            AuthorizesExecution = false,
        };
    }

    private static DurableRemediationInstanceMilestone Map(DurableRemediationCoverage.InstanceProgress progress) =>
        new()
        {
            InstanceId = progress.Target.InstanceId,
            ResourceId = progress.Target.ResourceId,
            MilestoneStatus = MapStatus(progress.Stage),
            TimelineAdvisoryGaps = progress.TimelineAdvisoryGaps.ToList(),
        };

    private static string MapStatus(DurableRemediationCoverage.Status status) =>
        status switch
        {
            DurableRemediationCoverage.Status.SourceCorrected => DurableRemediationMilestoneStatus.SourceCorrected,
            DurableRemediationCoverage.Status.Deployed => DurableRemediationMilestoneStatus.Deployed,
            DurableRemediationCoverage.Status.Verified => DurableRemediationMilestoneStatus.Verified,
            _ => DurableRemediationMilestoneStatus.Unknown,
        };

    private static DateTimeOffset ToUtcOffset(DateTimeOffset value)
    {
        DateTimeOffset utc = value.ToUniversalTime();

        return new DateTimeOffset(utc.UtcDateTime, TimeSpan.Zero);
    }
}