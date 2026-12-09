using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.RemediationInstances;

public static class RemediationInstanceTerraformDeploymentTraceReader
{
    public static RemediationInstanceTerraformDeploymentTraceAdvisory? TryRead(
        ProjectScopeKey projectScope,
        RemediationInstanceRecord instance,
        RemediationDeploymentProofReadback? deploymentProof,
        AdvisoryRemediationEvidence? advisory,
        DateTimeOffset asOfUtc,
        bool? inventoryObservedAllowBlobPublicAccess = null)
    {
        ArgumentNullException.ThrowIfNull(projectScope);
        ArgumentNullException.ThrowIfNull(instance);

        if (instance.CloudResourceId is not Guid resourceId || resourceId == Guid.Empty
            || asOfUtc.Offset != TimeSpan.Zero)
        {
            return null;
        }

        string? moduleAddress = string.IsNullOrWhiteSpace(instance.PatternKey)
            ? null
            : instance.PatternKey.Trim();

        string? sourceRevision = advisory?.FixedDeploymentArtifactSha256?.Trim().ToLowerInvariant();

        if (string.IsNullOrWhiteSpace(sourceRevision) && instance.PatternVersionId != Guid.Empty)
        {
            sourceRevision = instance.PatternVersionId.ToString("D");
        }

        if (string.IsNullOrWhiteSpace(moduleAddress)
            || string.IsNullOrWhiteSpace(sourceRevision)
            || instance.PatternVersionId == Guid.Empty)
        {
            return null;
        }

        Guid snapshotId = instance.VerificationSnapshotId
            ?? instance.ExecutionSnapshotId
            ?? Guid.Empty;

        if (snapshotId == Guid.Empty)
        {
            return null;
        }

        ProjectSnapshotScopeKey snapshotScope = ProjectSnapshotScopeKey.Create(projectScope, snapshotId);
        DateTimeOffset asOf = new(asOfUtc.UtcDateTime, TimeSpan.Zero);

        TerraformDeploymentPropertyTrace.Declaration declaration = new(
            projectScope,
            resourceId,
            moduleAddress,
            sourceRevision,
            instance.PatternVersionId,
            null);

        TerraformDeploymentPropertyTrace.Deployment? deployment = null;

        if (instance.ExecutionSnapshotId is Guid executionSnapshotId && executionSnapshotId != Guid.Empty
            && instance.ChangeImplementedUtc.HasValue)
        {
            deployment = new TerraformDeploymentPropertyTrace.Deployment(
                projectScope,
                resourceId,
                moduleAddress,
                sourceRevision,
                executionSnapshotId,
                executionSnapshotId,
                new DateTimeOffset(
                    DateTime.SpecifyKind(instance.ChangeImplementedUtc.Value, DateTimeKind.Utc),
                    TimeSpan.Zero),
                null);
        }

        TerraformDeploymentPropertyTrace.Observation? observation = null;

        if (instance.VerificationSnapshotId is Guid verificationSnapshotId && verificationSnapshotId != Guid.Empty
            && RemediationInstanceVerificationJson.TryReadVerificationPassed(instance.VerificationResultJson, verificationSnapshotId)
            && deploymentProof is not null)
        {
            Guid observationDeploymentId = deployment?.DeploymentId
                ?? instance.ExecutionSnapshotId
                ?? verificationSnapshotId;

            bool? observed = inventoryObservedAllowBlobPublicAccess
                ?? (string.Equals(deploymentProof.State, "current", StringComparison.Ordinal)
                    ? true
                    : string.Equals(deploymentProof.State, "stale", StringComparison.Ordinal) ? false : null);

            observation = new TerraformDeploymentPropertyTrace.Observation(
                snapshotScope,
                resourceId,
                observationDeploymentId,
                verificationSnapshotId,
                asOf,
                observed);
        }

        TerraformDeploymentPropertyTrace.Trace trace = TerraformDeploymentPropertyTrace.Build(
            snapshotScope,
            resourceId,
            declaration,
            deployment,
            observation,
            asOf);

        return new RemediationInstanceTerraformDeploymentTraceAdvisory
        {
            ModuleAddress = moduleAddress,
            SourceRevision = sourceRevision,
            MatchesDeploymentLineage = trace.MatchesDeploymentLineage,
            DivergesFromIntent = trace.DivergesFromIntent,
            InventoryObservedAllowBlobPublicAccess = inventoryObservedAllowBlobPublicAccess,
            AuthorizesExecution = false,
        };
    }
}