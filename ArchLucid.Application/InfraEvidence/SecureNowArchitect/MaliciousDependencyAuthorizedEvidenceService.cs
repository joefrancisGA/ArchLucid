using System.Security.Cryptography;
using System.Text;

using ArchLucid.Contracts.Common;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

using Microsoft.Extensions.Logging;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

internal sealed class MaliciousDependencyAuthorizedEvidenceService(
    IVerifiedMaliciousDependencyCatalogSource catalogSource,
    DependencyIdentityEvidenceService identityEvidenceService,
    IOperationalSecurityFindingIngestService findingIngestService,
    TimeProvider clock,
    ILogger<MaliciousDependencyAuthorizedEvidenceService> logger) : IMaliciousDependencyAuthorizedEvidenceService
{
    public async Task<MaliciousDependencyAuthorizedEvidenceResult> AssessIngestAsync(
        ScopeContext scope,
        MaliciousDependencyAuthorizedEvidenceRequest request,
        string actorId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();
        MaliciousDependencyAuthorizedEvidenceResult Unavailable() => new(false, false, 0, 0, 0);
        if (scope.TenantId == Guid.Empty || scope.WorkspaceId == Guid.Empty || scope.ProjectId == Guid.Empty ||
            request.Artifacts is not { Count: > 0 and <= 100 } ||
            request.IdentityBindingMaximumAge <= TimeSpan.Zero ||
            request.Scope.TenantId != scope.TenantId || request.Scope.WorkspaceId != scope.WorkspaceId ||
            request.Scope.ProjectId != scope.ProjectId ||
            string.IsNullOrWhiteSpace(request.Scope.ResourceId) ||
            string.IsNullOrWhiteSpace(request.Scope.DeploymentGeneration) || string.IsNullOrWhiteSpace(request.Scope.RuntimeFamily))
            return Unavailable();

                RuntimeObservationRequest observationScope = new(
            request.Scope.TenantId,
            request.Scope.WorkspaceId,
            request.Scope.ProjectId,
            request.Scope.ResourceId.Trim(),
            request.Scope.DeploymentGeneration.Trim(),
            request.Scope.RuntimeFamily.Trim());

        VerifiedDependencyCatalog? catalog = await catalogSource.ReadAsync(observationScope, cancellationToken);
        DateTimeOffset now = clock.GetUtcNow();
        if (catalog is null)
            return Unavailable();

        var mapped = new List<DependencyEvidenceArtifact>();
        foreach (MaliciousDependencyEvidenceArtifactInput artifact in request.Artifacts)
        {
            if (!MaliciousDependencyEvidenceArtifactMapper.TryMap(artifact, out DependencyEvidenceArtifact mappedArtifact))
                return new(true, false, 0, 0, 0);

            mapped.Add(mappedArtifact);
        }

        AuthorizedDependencyAssessmentResult assessment =
            DependencyEvidenceAssessment.AssessAuthorizedArtifacts(mapped, catalog, now);
        List<OperationalSecurityFindingIngestItem> ingestItems = [];
        int identityExposureCount = 0;

        foreach (MaliciousDependencyActionableFinding finding in assessment.ActionableFindings)
        {
            cancellationToken.ThrowIfCancellationRequested();
            DependencyObservation observation = assessment.Findings
                .First(row => row.Observation.Ecosystem == finding.Ecosystem &&
                    row.Observation.Package == finding.Package &&
                    row.Observation.Version == finding.Version &&
                    row.Observation.EvidenceId == finding.EvidenceId).Observation;
            DependencyIdentityEvidenceAssessment identityAssessment = await identityEvidenceService.AssessAsync(
                scope,
                observationScope,
                observation,
                new DependencyMatch(DependencyMatchState.Affected, finding.AdvisoryIds, finding.EvidenceId),
                request.IdentityBindingMaximumAge,
                cancellationToken);
            int perFindingExposureCount = identityAssessment.BindingEvidenceAvailable
                ? identityAssessment.Exposures.Count
                : 0;
            identityExposureCount += perFindingExposureCount;

            string advisoryList = string.Join(",", finding.AdvisoryIds);
            string summary = string.Join(";", MaliciousDependencyFindingPresenter.Summarize(finding));
            string sourceFindingId = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
                $"{finding.Ecosystem}|{finding.Package}|{finding.Version}|{finding.EvidenceId}|{advisoryList}")));
            ingestItems.Add(new OperationalSecurityFindingIngestItem
            {
                Provider = CloudProvider.Azure,
                SourceSystem = SecureNowArchitectConstants.SourceSystem,
                SourceFindingId = sourceFindingId,
                ControlId = SecureNowArchitectConstants.MaliciousDependencyControlId,
                ControlFramework = SecureNowArchitectConstants.SourceSystem,
                Title = $"Malicious dependency evidence: {finding.Package}@{finding.Version}",
                Description = summary,
                Severity = "High",
                Status = OperationalSecurityFindingStatus.Open,
                RawEvidenceReference = finding.EvidenceId,
                Metadata = new Dictionary<string, string?>
                {
                    ["maliciousDependency.ecosystem"] = finding.Ecosystem,
                    ["maliciousDependency.package"] = finding.Package,
                    ["maliciousDependency.version"] = finding.Version,
                    ["maliciousDependency.advisoryIds"] = advisoryList,
                    ["maliciousDependency.evidenceKind"] = finding.EvidenceKind.ToString(),
                    ["maliciousDependency.catalogEvidenceId"] = catalog.EvidenceId,
                    ["maliciousDependency.identityExposureCount"] = perFindingExposureCount.ToString(),
                },
            });
        }

        if (ingestItems.Count == 0)
            return new(true, assessment.AllInventoriesParsedCompletely, 0, 0, identityExposureCount);

        OperationalSecurityFindingBatchIngestResult ingestResult = await findingIngestService.IngestBatchAsync(
            scope,
            ingestItems,
            actorId,
            cancellationToken);
        int ingested = ingestResult.Items.Count(static item => item.Succeeded);
        if (ingested != ingestItems.Count)
        {
            logger.LogWarning(
                "Malicious dependency ingest partial success. Requested={Requested} Succeeded={Succeeded}.",
                ingestItems.Count,
                ingested);
        }

        return new(true, assessment.AllInventoriesParsedCompletely, assessment.ActionableFindings.Count, ingested,
            identityExposureCount);
    }
}
