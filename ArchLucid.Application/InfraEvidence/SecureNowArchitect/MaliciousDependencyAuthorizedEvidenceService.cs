using System.Security.Cryptography;
using System.Text;

using ArchLucid.Contracts.Common;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

using Microsoft.Extensions.Logging;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

internal sealed class MaliciousDependencyAuthorizedEvidenceService(
    IMaliciousDependencyPreInstallGateService preInstallGateService,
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
        MaliciousDependencyAuthorizedEvidenceResult Unavailable() =>
            new(false, false, 0, 0, 0, 0, [], null);

        if (scope.TenantId == Guid.Empty || scope.WorkspaceId == Guid.Empty || scope.ProjectId == Guid.Empty ||
            request.Artifacts is not { Count: > 0 and <= 100 } ||
            request.IdentityBindingMaximumAge <= TimeSpan.Zero ||
            request.Scope.TenantId != scope.TenantId || request.Scope.WorkspaceId != scope.WorkspaceId ||
            request.Scope.ProjectId != scope.ProjectId ||
            string.IsNullOrWhiteSpace(request.Scope.ResourceId) ||
            string.IsNullOrWhiteSpace(request.Scope.DeploymentGeneration) ||
            string.IsNullOrWhiteSpace(request.Scope.RuntimeFamily))
            return Unavailable();

        RuntimeObservationRequest observationScope = new(
            request.Scope.TenantId,
            request.Scope.WorkspaceId,
            request.Scope.ProjectId,
            request.Scope.ResourceId.Trim(),
            request.Scope.DeploymentGeneration.Trim(),
            request.Scope.RuntimeFamily.Trim());


        MaliciousDependencyPreInstallGateResult? preInstallGate = null;
        if (!string.IsNullOrWhiteSpace(request.PreInstallPolicyMode))
        {
            preInstallGate = await preInstallGateService.EvaluateAsync(
                scope,
                request,
                request.PreInstallPolicyMode,
                request.PreInstallExceptions,
                cancellationToken);

            if (preInstallGate.Mode == MaliciousDependencyInstallPolicyMode.Block &&
                preInstallGate.Decisions.Any(d => d.Decision == "Block"))
            {
                return new(true, preInstallGate.DataUnavailable, preInstallGate.Decisions.Count, 0, 0, 0, [], preInstallGate);
            }
        }

        VerifiedDependencyCatalog? catalog = await catalogSource.ReadAsync(observationScope, cancellationToken);
        DateTimeOffset now = clock.GetUtcNow();

        if (catalog is null)
            return Unavailable();

        var mapped = new List<DependencyEvidenceArtifact>();
        foreach (MaliciousDependencyEvidenceArtifactInput artifact in request.Artifacts)
        {
            if (!MaliciousDependencyEvidenceArtifactMapper.TryMap(artifact, out DependencyEvidenceArtifact mappedArtifact))
                return new(true, false, 0, 0, 0, 0, [], null);

            mapped.Add(mappedArtifact);
        }

        AuthorizedDependencyAssessmentResult assessment =
            DependencyEvidenceAssessment.AssessAuthorizedArtifacts(mapped, catalog, now);
        List<OperationalSecurityFindingIngestItem> ingestItems = [];
        List<MaliciousDependencyIdentityExposureSummary> exposureSummaries = [];
        int identityExposureCount = 0;
        List<bool> ingestIsBlastRadius = [];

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

            int perFindingExposureCount = 0;
            string advisoryList = string.Join(",", finding.AdvisoryIds);
            string dependencySourceFindingId = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
                $"{finding.Ecosystem}|{finding.Package}|{finding.Version}|{finding.EvidenceId}|{advisoryList}")));

            if (identityAssessment.BindingEvidenceAvailable)
            {
                foreach (DependencyIdentityExposure exposure in identityAssessment.Exposures)
                {
                    MaliciousDependencyIdentityExposureSummary summary =
                        MaliciousDependencyIdentityBlastRadiusPresenter.ToSummary(exposure);
                    exposureSummaries.Add(summary);
                    perFindingExposureCount++;
                    ingestIsBlastRadius.Add(true);
                    string blastSourceId = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
                        $"{finding.EvidenceId}|{summary.IdentityFingerprint}|{summary.BindingEvidenceFingerprint}")));
                    ingestItems.Add(new OperationalSecurityFindingIngestItem
                    {
                        Provider = CloudProvider.Azure,
                        SourceSystem = SecureNowArchitectConstants.SourceSystem,
                        SourceFindingId = blastSourceId,
                        ControlId = SecureNowArchitectConstants.DependencyIdentityBlastRadiusControlId,
                        ControlFramework = SecureNowArchitectConstants.SourceSystem,
                        Title = "Potential dependency identity blast radius (unverified reachability)",
                        Description = MaliciousDependencyIdentityBlastRadiusPresenter.SummarizeExposure(summary),
                        Severity = "Medium",
                        Status = OperationalSecurityFindingStatus.Open,
                        RawEvidenceReference = finding.EvidenceId,
                        Metadata = new Dictionary<string, string?>
                        {
                            ["maliciousDependency.parentSourceFindingId"] = dependencySourceFindingId,
                            ["maliciousDependency.identityFingerprint"] = summary.IdentityFingerprint,
                            ["maliciousDependency.grantedCapabilityCount"] =
                                summary.GrantedCapabilityCount.ToString(System.Globalization.CultureInfo.InvariantCulture),
                            ["maliciousDependency.bindingEvidenceFingerprint"] = summary.BindingEvidenceFingerprint,
                            ["maliciousDependency.reachabilityEvidenceClass"] = summary.ReachabilityEvidenceClass,
                            ["maliciousDependency.reachableResourceFingerprints"] = string.Join(",", summary.ReachableResourceFingerprints),
                            ["maliciousDependency.containmentRecommendations"] = string.Join(";", summary.ContainmentRecommendations),
                            ["maliciousDependency.advisoryIds"] = advisoryList,
                            ["maliciousDependency.package"] = finding.Package,
                            ["maliciousDependency.version"] = finding.Version,
                        },
                    });
                }
            }

            identityExposureCount += perFindingExposureCount;

            string findingSummary = string.Join(";", MaliciousDependencyFindingPresenter.Summarize(finding));
            var metadata = new Dictionary<string, string?>
            {
                ["maliciousDependency.ecosystem"] = finding.Ecosystem,
                ["maliciousDependency.package"] = finding.Package,
                ["maliciousDependency.version"] = finding.Version,
                ["maliciousDependency.advisoryIds"] = advisoryList,
                ["maliciousDependency.evidenceKind"] = finding.EvidenceKind.ToString(),
                ["maliciousDependency.catalogEvidenceId"] = catalog.EvidenceId,
                ["maliciousDependency.identityExposureCount"] = perFindingExposureCount.ToString(),
            };

            if (perFindingExposureCount > 0)
            {
                metadata["maliciousDependency.identityFingerprints"] = string.Join(",",
                    exposureSummaries.TakeLast(perFindingExposureCount).Select(row => row.IdentityFingerprint));
            }

            ingestItems.Add(new OperationalSecurityFindingIngestItem
            {
                Provider = CloudProvider.Azure,
                SourceSystem = SecureNowArchitectConstants.SourceSystem,
                SourceFindingId = dependencySourceFindingId,
                ControlId = SecureNowArchitectConstants.MaliciousDependencyControlId,
                ControlFramework = SecureNowArchitectConstants.SourceSystem,
                Title = $"Malicious dependency evidence: {finding.Package}@{finding.Version}",
                Description = findingSummary,
                Severity = "High",
                Status = OperationalSecurityFindingStatus.Open,
                RawEvidenceReference = finding.EvidenceId,
                Metadata = metadata,
            });
            ingestIsBlastRadius.Add(false);
        }

        if (ingestItems.Count == 0)
        {
            return new(true, assessment.AllInventoriesParsedCompletely, 0, 0, 0, identityExposureCount,
                exposureSummaries, preInstallGate);
        }

        OperationalSecurityFindingBatchIngestResult ingestResult = await findingIngestService.IngestBatchAsync(
            scope,
            ingestItems,
            actorId,
            cancellationToken);
        int succeeded = ingestResult.Items.Count(static item => item.Succeeded);
        if (succeeded != ingestItems.Count)
        {
            logger.LogWarning(
                "Malicious dependency ingest partial success. Requested={Requested} Succeeded={Succeeded}.",
                ingestItems.Count,
                succeeded);
        }

        int dependencyIngested = 0;
        int blastRadiusIngested = 0;
        for (int i = 0; i < ingestResult.Items.Count && i < ingestIsBlastRadius.Count; i++)
        {
            if (!ingestResult.Items[i].Succeeded)
                continue;
            if (ingestIsBlastRadius[i])
                blastRadiusIngested++;
            else
                dependencyIngested++;
        }

        return new(true, assessment.AllInventoriesParsedCompletely, assessment.ActionableFindings.Count,
            dependencyIngested, blastRadiusIngested, identityExposureCount, exposureSummaries, preInstallGate);
    }
}

