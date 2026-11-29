using ArchLucid.Application.InfraEvidence.EvidenceReconciliation;
using ArchLucid.Contracts.Findings;

using Reconciliation = ArchLucid.Application.InfraEvidence.EvidenceReconciliation.EvidenceReconciliation;

namespace ArchLucid.Application.InfraEvidence.EvidenceContradictions;

/// <summary>Runs the typed reconciliation path and routes only independently pinned material disputes.</summary>
public sealed class EvidenceContradictionWorkflow(ScopedEvidenceReconciler reconciler, EvidenceContradictionReporter reporter)
{
    public async Task<(Reconciliation.Result Reconciliation, EvidenceContradictionReport? Report)> AssessAsync(
        Reconciliation.Request request, IReadOnlyList<Reconciliation.VersionedAssertion> evidence,
        FindingSeverity plausibleSeverity, ConsequenceMateriality materiality,
        EvidenceContradictionReporter.EvidencePin? pin = null, IReadOnlyEvidenceReconciliationProbe? probe = null,
        CancellationToken cancellationToken = default)
    {
        var result = await reconciler.ReconcileAsync(request, evidence, probe, cancellationToken).ConfigureAwait(false);
        var summary = reporter.Build(request.Authority, result, plausibleSeverity, materiality);

        if (summary is not null && pin is not null && request.Mode == Reconciliation.Mode.Current)
            await reporter.RouteAsync(request.Authority, result, plausibleSeverity, materiality, pin, cancellationToken)
                .ConfigureAwait(false);

        return (result, summary);
    }
}
