using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Findings;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.InfraEvidence.AnalyticalCapabilities;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Models;

using Microsoft.Extensions.Configuration;

using Reconciliation = ArchLucid.Application.InfraEvidence.EvidenceReconciliation.EvidenceReconciliation;

namespace ArchLucid.Application.InfraEvidence.EvidenceContradictions;

/// <summary>Queues existing, exact-pin evidence before findings emit. Reconciliation still determines the outcome.</summary>
public sealed class EvidenceContradictionRetentionWorkPlanner(IConfiguration configuration,
    IEnumerable<IAuthorityContradictionObservationSource>? sources = null) : IEvidenceContradictionRetentionWorkPlanner
{
    internal const string SampleRunIdKey = "AnalysisExecution:EvidenceContradictionRetentionSampleRunId";

    private const int MaximumCases = 32;
    private const int MaximumObservations = 32;

    public async Task TryEnqueueForAuthorityRunAsync(RunRecord run, FindingAnalysisContext? analysisContext,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(run);
        cancellationToken.ThrowIfCancellationRequested();

        if (analysisContext?.HeldCheckLedger is not HeldCheckLedger ledger || run.RunId == Guid.Empty
            || analysisContext.RunId != run.RunId || run.ArchivedUtc is not null
            || run.TenantId == Guid.Empty || run.WorkspaceId == Guid.Empty || run.ScopeProjectId == Guid.Empty
            || analysisContext.ContextSnapshotId == Guid.Empty
            || !PinnedEvidenceContradiction.IsDigest(analysisContext.ContextCanonicalFingerprint))
            return;

        var project = ProjectScopeKey.Create(run.TenantId, run.WorkspaceId, run.ScopeProjectId);
        var binding = new ResourceAnalysisCoverage.Binding(ProjectSnapshotScopeKey.Create(project, analysisContext.ContextSnapshotId),
            analysisContext.ContextCanonicalFingerprint!);
        var expected = new EvidenceContradictionReporter.EvidencePin(binding, run.RunId, analysisContext.ContextSnapshotId);
        HashSet<(Guid Resource, EvidenceAuthority.Claim Claim)> seen = [];
        foreach (var source in sources ?? [])
        {
            var items = await source.ReadAsync(expected, cancellationToken).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            if (items.Count > MaximumCases)
                continue;
            foreach (var work in items)
            {
                if (Qualifies(work, expected) && seen.Add((work.Request.Authority.CloudResourceId, work.Request.Authority.Claim)))
                    ledger.EnqueueEvidenceContradictionRetentionWork(work);
                if (seen.Count == MaximumCases)
                    return;
            }
        }

        // The legacy material-run list used to synthesize observations. Only the explicit diagnostic sample ID
        // can still request a sample, and never if authenticated source work was found.
        if (seen.Count == 0 && Guid.TryParse(configuration[SampleRunIdKey], out Guid sampleRun) && sampleRun == run.RunId
            && EvidenceContradictionRetentionAuthoritySample.TryCreate(project, run.RunId, expected.EvidenceArtifactId,
                binding.EvidenceFingerprint) is { } sample)
        {
            ledger.EnqueueEvidenceContradictionRetentionWork(sample);
        }
    }

    private static bool Qualifies(EvidenceContradictionRetentionWorkItem? item,
        EvidenceContradictionReporter.EvidencePin expected)
    {
        if (item is not { Request: { Mode: Reconciliation.Mode.Current, Authority: { } authority },
                Evidence: { Count: >= 2 and <= MaximumObservations } evidence } || item.Pin != expected
            || authority.AuthorizedBinding != expected.Binding || authority.CloudResourceId == Guid.Empty
            || authority.Claim is null || authority.Capability?.Release?.Engine?.Product != AnalyticalCapability.Product.ArchLucid
            || (item.PlausibleSeverity is not (FindingSeverity.Error or FindingSeverity.Critical)
                && item.Materiality is not (ConsequenceMateriality.Significant or ConsequenceMateriality.Critical)))
            return false;

        if (evidence.Any(row => row?.Assertion is not { ProvenanceVerified: true, CollectionPermissionVerified: true,
                Provenance: ProvenanceKind.ObservedFact, Completeness: AnalyticalCapability.EvidenceStatus.Complete } a
            || a.Binding != expected.Binding || a.CloudResourceId != authority.CloudResourceId || a.Claim != authority.Claim
            || string.IsNullOrWhiteSpace(a.Source) || string.IsNullOrWhiteSpace(a.EvidenceReference)))
            return false;

        var current = evidence.Select(row => row.Assertion).Where(a => a.ObservedAt <= authority.AsOf
            && a.ApplicableFrom <= authority.AsOf && authority.AsOf < a.ApplicableUntil).ToArray();
        return current.Any(first => current.Any(second =>
            !string.Equals(first.Source, second.Source, StringComparison.OrdinalIgnoreCase)
            && !string.Equals(first.EvidenceReference, second.EvidenceReference, StringComparison.OrdinalIgnoreCase)
            && first.Value != second.Value));
    }
}
