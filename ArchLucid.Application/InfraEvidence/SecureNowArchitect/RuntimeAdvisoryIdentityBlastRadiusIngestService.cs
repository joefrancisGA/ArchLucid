using System.Security.Cryptography;
using System.Text;

using ArchLucid.Contracts.Common;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

internal sealed class RuntimeAdvisoryIdentityBlastRadiusIngestService(
    IVerifiedRuntimeAdvisoryCatalogSource catalogs,
    RuntimeAdvisoryIdentityBlastRadiusService blastRadius,
    IOperationalSecurityFindingIngestService findingIngestService)
{
    public async Task<int> IngestForAssessmentAsync(
        ScopeContext scope,
        RuntimeObservationRequest request,
        RuntimeCatalogAssessment assessment,
        TimeSpan maximumAge,
        string actorId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(assessment);
        cancellationToken.ThrowIfCancellationRequested();

        if (scope.TenantId == Guid.Empty || !assessment.CatalogCurrent || assessment.Findings.Count == 0 ||
            string.IsNullOrWhiteSpace(actorId))
            return 0;

        VerifiedRuntimeAdvisoryCatalog? catalog = await catalogs.ReadAsync(request, cancellationToken);
        if (catalog is null || catalog.Entries.Count == 0)
            return 0;

        List<OperationalSecurityFindingIngestItem> ingestItems = [];

        foreach (RuntimeAdvisoryFindingCandidate finding in assessment.Findings)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (finding.Scope != request || string.IsNullOrWhiteSpace(finding.AdvisoryId))
                continue;

            VerifiedRuntimeAdvisory? advisory = catalog.Entries.FirstOrDefault(row =>
                string.Equals(row.AdvisoryId, finding.AdvisoryId, StringComparison.OrdinalIgnoreCase));

            if (advisory is null)
                continue;

            IReadOnlyList<MaliciousDependencyIdentityExposureSummary> summaries = await blastRadius.AssessAsync(
                scope,
                request,
                advisory,
                maximumAge,
                cancellationToken);

            foreach (MaliciousDependencyIdentityExposureSummary summary in summaries)
            {
                string blastSourceId = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
                    $"{finding.AdvisoryEvidenceId}|{summary.IdentityFingerprint}|{summary.BindingEvidenceFingerprint}")));

                ingestItems.Add(new OperationalSecurityFindingIngestItem
                {
                    Provider = CloudProvider.Azure,
                    SourceSystem = SecureNowArchitectConstants.SourceSystem,
                    SourceFindingId = blastSourceId,
                    ControlId = SecureNowArchitectConstants.CloudAdvisoryIdentityBlastRadiusControlId,
                    ControlFramework = SecureNowArchitectConstants.SourceSystem,
                    Title = "Cloud advisory correlated dependency identity blast radius",
                    Description = MaliciousDependencyIdentityBlastRadiusPresenter.SummarizeExposure(summary),
                    Severity = "Medium",
                    Status = OperationalSecurityFindingStatus.Open,
                    RawEvidenceReference = finding.AdvisoryEvidenceId,
                    Metadata = new Dictionary<string, string?>
                    {
                        ["runtimeAdvisory.parentAdvisoryId"] = finding.AdvisoryId,
                        ["runtimeAdvisory.catalogEvidenceId"] = finding.CatalogEvidenceId,
                        ["runtimeAdvisory.runtimeEvidenceReference"] = finding.RuntimeEvidenceReference,
                        ["maliciousDependency.identityFingerprint"] = summary.IdentityFingerprint,
                        ["maliciousDependency.grantedCapabilityCount"] =
                            summary.GrantedCapabilityCount.ToString(System.Globalization.CultureInfo.InvariantCulture),
                        ["maliciousDependency.bindingEvidenceFingerprint"] = summary.BindingEvidenceFingerprint,
                        ["maliciousDependency.reachabilityEvidenceClass"] = summary.ReachabilityEvidenceClass,
                        ["maliciousDependency.reachableResourceFingerprints"] = string.Join(",", summary.ReachableResourceFingerprints),
                        ["maliciousDependency.containmentRecommendations"] = string.Join(";", summary.ContainmentRecommendations),
                    },
                });
            }
        }

        if (ingestItems.Count == 0)
            return 0;

        OperationalSecurityFindingBatchIngestResult ingestResult = await findingIngestService.IngestBatchAsync(
            scope,
            ingestItems,
            actorId,
            cancellationToken);

        return ingestResult.Items.Count(static item => item.Succeeded);
    }
}
