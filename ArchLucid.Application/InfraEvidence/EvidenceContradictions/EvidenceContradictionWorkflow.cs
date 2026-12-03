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
        var (result, summary) = await AssessReportAsync(request, evidence, plausibleSeverity, materiality, probe, cancellationToken)
            .ConfigureAwait(false);

        if (summary is not null && pin is not null && request.Mode == Reconciliation.Mode.Current)
            await reporter.RouteAsync(request.Authority, result, plausibleSeverity, materiality, pin, cancellationToken)
                .ConfigureAwait(false);

        return (result, summary);
    }

    /// <summary>Retains the authoritative assessment pin alongside the advisory report before any read projection.</summary>
    public async Task<(Reconciliation.Result Reconciliation, EvidenceContradictionReport? Report,
        PinnedEvidenceContradiction? Pinned)> AssessPinnedAsync(
        Reconciliation.Request request, IReadOnlyList<Reconciliation.VersionedAssertion> evidence,
        FindingSeverity plausibleSeverity, ConsequenceMateriality materiality, EvidenceContradictionReporter.EvidencePin pin,
        IReadOnlyEvidenceReconciliationProbe? probe = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pin);
        var (result, report) = await AssessReportAsync(request, evidence, plausibleSeverity, materiality, probe, cancellationToken)
            .ConfigureAwait(false);
        var pinned = PinnedEvidenceContradiction.Create(report, pin);

        if (pinned is not null && request.Mode == Reconciliation.Mode.Current)
            await reporter.RouteAsync(request.Authority, result, plausibleSeverity, materiality, pin, cancellationToken)
                .ConfigureAwait(false);

        return (result, report, pinned);
    }

    private async Task<(Reconciliation.Result, EvidenceContradictionReport?)> AssessReportAsync(
        Reconciliation.Request request, IReadOnlyList<Reconciliation.VersionedAssertion> evidence,
        FindingSeverity plausibleSeverity, ConsequenceMateriality materiality, IReadOnlyEvidenceReconciliationProbe? probe,
        CancellationToken cancellationToken)
    {
        var result = await reconciler.ReconcileAsync(request, evidence, probe, cancellationToken).ConfigureAwait(false);
        return (result, reporter.Build(request.Authority, result, plausibleSeverity, materiality));
    }
}
