using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.InfraEvidence.RemediationInstances;

public interface IDurableRemediationCoverageApplicationService
{
    DurableRemediationCoverageResponse Evaluate(
        ProjectScopeKey scope,
        DurableRemediationCoverageEvaluateRequest request,
        DateTimeOffset evaluatedUtc);
}

public sealed class DurableRemediationCoverageApplicationService : IDurableRemediationCoverageApplicationService
{
    public DurableRemediationCoverageResponse Evaluate(
        ProjectScopeKey scope,
        DurableRemediationCoverageEvaluateRequest request,
        DateTimeOffset evaluatedUtc)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(request);

        if (evaluatedUtc.Offset != TimeSpan.Zero)
        {
            throw new ArgumentException("Evaluation timestamp must be UTC.", nameof(evaluatedUtc));
        }

        IReadOnlyList<DurableRemediationCoverage.Target> targets = request.AffectedInstances
            .Select(row => new DurableRemediationCoverage.Target(row.InstanceId, row.ResourceId))
            .ToArray();

        DurableRemediationCoverage.SourceReceipt? source = request.SourceCorrection is null
            ? null
            : new DurableRemediationCoverage.SourceReceipt(scope, request.SourceCorrection.SourceRevision.Trim(),
                request.SourceCorrection.EvidenceId);

        DurableRemediationCoverage.DeploymentReceipt[] deployments = request.Deployments
            .Select(row => new DurableRemediationCoverage.DeploymentReceipt(
                scope,
                new DurableRemediationCoverage.Target(row.Target.InstanceId, row.Target.ResourceId),
                row.SourceRevision.Trim(),
                row.DeploymentId,
                row.DeployedUtc.UtcDateTime == row.DeployedUtc ? row.DeployedUtc : row.DeployedUtc.ToUniversalTime()))
            .ToArray();

        DurableRemediationCoverage.ObservationReceipt[] observations = request.Observations
            .Select(row => new DurableRemediationCoverage.ObservationReceipt(
                scope,
                new DurableRemediationCoverage.Target(row.Target.InstanceId, row.Target.ResourceId),
                row.DeploymentId,
                row.ObservedUtc.UtcDateTime == row.ObservedUtc ? row.ObservedUtc : row.ObservedUtc.ToUniversalTime(),
                row.ExpiresUtc.UtcDateTime == row.ExpiresUtc ? row.ExpiresUtc : row.ExpiresUtc.ToUniversalTime(),
                row.EvidenceId,
                row.ControlEffective))
            .ToArray();

        DurableRemediationCoverage.Report report = DurableRemediationCoverage.Evaluate(
            scope,
            source,
            targets,
            deployments,
            observations,
            evaluatedUtc);

        return new DurableRemediationCoverageResponse
        {
            AllVerified = report.AllVerified,
            Instances = report.Instances.Select(MapProgress).ToList(),
        };
    }

    private static DurableRemediationInstanceProgressDto MapProgress(DurableRemediationCoverage.InstanceProgress row) =>
        new()
        {
            Target = new DurableRemediationInstanceTarget
            {
                InstanceId = row.Target.InstanceId,
                ResourceId = row.Target.ResourceId,
            },
            Stage = MapStage(row.Stage),
        };

    private static string MapStage(DurableRemediationCoverage.Status stage) =>
        stage switch
        {
            DurableRemediationCoverage.Status.SourceCorrected => DurableRemediationMilestoneKind.SourceCorrected,
            DurableRemediationCoverage.Status.Deployed => DurableRemediationMilestoneKind.Deployed,
            DurableRemediationCoverage.Status.Verified => DurableRemediationMilestoneKind.Verified,
            _ => DurableRemediationMilestoneKind.Unknown,
        };
}