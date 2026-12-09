using System.Text.Json;
using System.Text.Json.Nodes;

using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

using RemediationInstanceStatus = ArchLucid.Core.InfraEvidence.RemediationInstanceStatus;

namespace ArchLucid.Application.InfraEvidence.RemediationInstances;

/// <summary>FND-144: persist milestone evaluation alongside verify artifacts (not execution approval).</summary>
internal static class RemediationInstanceVerifyDurableMilestoneEnricher
{
    private static readonly DurableRemediationVerificationService Evaluator = new();

    private static readonly JsonSerializerOptions CamelCase = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    internal static string Enrich(
        string resultJson,
        ProjectScopeKey scope,
        RemediationInstanceRecord instance,
        bool verificationPassed,
        Guid verificationSnapshotId,
        Guid executionSnapshotId,
        DateTime? executionCapturedUtc,
        DateTime? verificationCapturedUtc,
        AdvisoryRemediationEvidence? advisory,
        IReadOnlyList<RemediationInstanceRecord>? correlatedInstances = null)
    {
        if (string.IsNullOrWhiteSpace(resultJson)
            || instance.InstanceId == Guid.Empty
            || instance.CloudResourceId is not Guid resourceId
            || resourceId == Guid.Empty)
        {
            return resultJson;
        }

        try
        {
            JsonNode? root = JsonNode.Parse(resultJson);

            if (root is not JsonObject obj)
            {
                return resultJson;
            }

            DurableRemediationVerificationRequest request = BuildRequest(
                instance,
                resourceId,
                verificationPassed,
                executionSnapshotId,
                executionCapturedUtc,
                verificationSnapshotId,
                verificationCapturedUtc,
                advisory,
                correlatedInstances);

            if (!verificationCapturedUtc.HasValue)
            {
                return resultJson;
            }

            DateTimeOffset nowUtc = new(
                DateTime.SpecifyKind(verificationCapturedUtc.Value, DateTimeKind.Utc),
                TimeSpan.Zero);

            DurableRemediationVerificationResponse evaluation = Evaluator.Evaluate(scope, request, nowUtc);
            DurableRemediationInstanceMilestone? milestone = evaluation.Instances
                .FirstOrDefault(row => row.InstanceId == instance.InstanceId);

            if (milestone is null)
            {
                return resultJson;
            }

            obj["durableMilestone"] = JsonSerializer.SerializeToNode(new
            {
                milestoneStatus = milestone.MilestoneStatus,
                timelineAdvisoryGaps = milestone.TimelineAdvisoryGaps,
                evaluatedUtc = nowUtc,
                evaluation,
                authorizesExecution = false,
            }, CamelCase);

            return obj.ToJsonString();
        }
        catch (JsonException)
        {
            return resultJson;
        }
    }

    private static DurableRemediationVerificationRequest BuildRequest(
        RemediationInstanceRecord instance,
        Guid resourceId,
        bool verificationPassed,
        Guid executionSnapshotId,
        DateTime? executionCapturedUtc,
        Guid verificationSnapshotId,
        DateTime? verificationCapturedUtc,
        AdvisoryRemediationEvidence? advisory,
        IReadOnlyList<RemediationInstanceRecord>? correlatedInstances)
    {
        string? sourceRevision = advisory?.FixedDeploymentArtifactSha256;

        if (string.IsNullOrWhiteSpace(sourceRevision))
        {
            sourceRevision = instance.PatternVersionId == Guid.Empty
                ? null
                : instance.PatternVersionId.ToString("D");
        }

        HashSet<Guid> targetIds = [instance.InstanceId];

        if (correlatedInstances is not null)
        {
            foreach (RemediationInstanceRecord row in correlatedInstances)
            {
                if (row.InstanceId != Guid.Empty
                    && row.InstanceId != instance.InstanceId
                    && row.CloudResourceId is Guid correlatedResource
                    && correlatedResource != Guid.Empty
                    && targetIds.Add(row.InstanceId)
                    && targetIds.Count >= 128)
                {
                    break;
                }
            }
        }

        List<DurableRemediationTargetReceipt> targets = targetIds
            .Select(id =>
            {
                RemediationInstanceRecord? row = id == instance.InstanceId
                    ? instance
                    : correlatedInstances?.FirstOrDefault(candidate => candidate.InstanceId == id);
                Guid resource = row?.CloudResourceId ?? resourceId;
                return new DurableRemediationTargetReceipt { InstanceId = id, ResourceId = resource };
            })
            .ToList();

        DurableRemediationVerificationRequest request = new()
        {
            SourceRevision = sourceRevision,
            SourceEvidenceId = instance.PatternVersionId == Guid.Empty ? null : instance.PatternVersionId,
            Targets = targets,
        };

        void AddDeployment(RemediationInstanceRecord row, Guid deploymentSnapshotId, DateTime? deployedUtc)
        {
            if (deploymentSnapshotId == Guid.Empty
                || !deployedUtc.HasValue
                || row.CloudResourceId is not Guid deploymentResource
                || deploymentResource == Guid.Empty)
            {
                return;
            }

            request.Deployments.Add(new DurableRemediationDeploymentReceipt
            {
                InstanceId = row.InstanceId,
                ResourceId = deploymentResource,
                SourceRevision = sourceRevision ?? row.PatternVersionId.ToString("D"),
                DeploymentId = deploymentSnapshotId,
                DeployedUtc = new DateTimeOffset(DateTime.SpecifyKind(deployedUtc.Value, DateTimeKind.Utc), TimeSpan.Zero),
            });
        }

        AddDeployment(instance, executionSnapshotId, executionCapturedUtc);

        if (correlatedInstances is not null)
        {
            foreach (RemediationInstanceRecord row in correlatedInstances)
            {
                if (row.InstanceId == instance.InstanceId || row.ExecutionSnapshotId is not Guid executionId)
                {
                    continue;
                }

                AddDeployment(row, executionId, row.ChangeImplementedUtc);
            }
        }

        if (verificationCapturedUtc.HasValue && verificationSnapshotId != Guid.Empty)
        {
            DateTimeOffset observed = new(
                DateTime.SpecifyKind(verificationCapturedUtc.Value, DateTimeKind.Utc),
                TimeSpan.Zero);

            request.Observations.Add(new DurableRemediationObservationReceipt
            {
                InstanceId = instance.InstanceId,
                ResourceId = resourceId,
                DeploymentId = executionSnapshotId == Guid.Empty ? verificationSnapshotId : executionSnapshotId,
                ObservedUtc = observed,
                ExpiresUtc = observed.AddHours(24),
                EvidenceId = verificationSnapshotId,
                ControlEffective = verificationPassed,
            });
        }

        if (correlatedInstances is not null && verificationCapturedUtc.HasValue)
        {
            DateTimeOffset bundleObservedUtc = new(
                DateTime.SpecifyKind(verificationCapturedUtc.Value, DateTimeKind.Utc),
                TimeSpan.Zero);

            foreach (RemediationInstanceRecord peer in correlatedInstances)
            {
                TryAddPeerRuntimeObservation(request, peer, instance.InstanceId, bundleObservedUtc);
            }
        }

        return request;
    }

    private static void TryAddPeerRuntimeObservation(
        DurableRemediationVerificationRequest request,
        RemediationInstanceRecord peer,
        Guid verifyingInstanceId,
        DateTimeOffset bundleObservedUtc)
    {
        if (peer.InstanceId == verifyingInstanceId
            || peer.InstanceId == Guid.Empty
            || peer.CloudResourceId is not Guid peerResourceId
            || peerResourceId == Guid.Empty
            || peer.ExecutionSnapshotId is not Guid peerExecutionSnapshotId
            || peerExecutionSnapshotId == Guid.Empty
            || peer.VerificationSnapshotId is not Guid peerVerificationSnapshotId
            || peerVerificationSnapshotId == Guid.Empty)
        {
            return;
        }

        if (peer.Status is not (RemediationInstanceStatus.Verified or RemediationInstanceStatus.VerificationFailed))
        {
            return;
        }

        bool controlEffective = RemediationInstanceVerificationJson.TryReadVerificationPassed(
            peer.VerificationResultJson,
            peerVerificationSnapshotId);

        DateTimeOffset observedUtc = peer.VerifiedUtc.HasValue
            ? new DateTimeOffset(DateTime.SpecifyKind(peer.VerifiedUtc.Value, DateTimeKind.Utc), TimeSpan.Zero)
            : bundleObservedUtc;

        request.Observations.Add(new DurableRemediationObservationReceipt
        {
            InstanceId = peer.InstanceId,
            ResourceId = peerResourceId,
            DeploymentId = peerExecutionSnapshotId,
            ObservedUtc = observedUtc,
            ExpiresUtc = observedUtc.AddHours(24),
            EvidenceId = peerVerificationSnapshotId,
            ControlEffective = controlEffective,
        });
    }
}