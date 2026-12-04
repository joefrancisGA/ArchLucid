using ArchLucid.Application.InfraEvidence.EvidenceReconciliation;
using ArchLucid.Contracts.Findings;

using Reconciliation = ArchLucid.Application.InfraEvidence.EvidenceReconciliation.EvidenceReconciliation;

namespace ArchLucid.Application.InfraEvidence.EvidenceContradictions;

/// <summary>Runs the typed reconciliation path and routes only independently pinned material disputes.</summary>
public sealed class EvidenceContradictionWorkflow(ScopedEvidenceReconciler reconciler, EvidenceContradictionReporter reporter,
    EvidenceContradictionArtifact? artifacts = null)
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

    /// <summary>Current assessment producer entry point. Persist the advisory evidence before routing a linked case.</summary>
    public async Task<(Reconciliation.Result Reconciliation, EvidenceContradictionReport? Report, string? RecordedDigest)>
        AssessAndRetainAsync(Reconciliation.Request request, IReadOnlyList<Reconciliation.VersionedAssertion> evidence,
            FindingSeverity plausibleSeverity, ConsequenceMateriality materiality, EvidenceContradictionReporter.EvidencePin pin,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pin);
        var (result, report) = await AssessReportAsync(request, evidence, plausibleSeverity, materiality, null, cancellationToken)
            .ConfigureAwait(false);
        var pinned = PinnedEvidenceContradiction.Create(report, pin);
        if (request.Mode != Reconciliation.Mode.Current || artifacts is null || pinned is null)
            return (result, report, null);

        string? digest = await artifacts.TryWriteAsync(pinned, cancellationToken).ConfigureAwait(false);
        if (digest is not null)
            await reporter.RouteAsync(request.Authority, result, plausibleSeverity, materiality, pin, cancellationToken)
                .ConfigureAwait(false);

        return (result, report, digest);
    }

    /// <summary>Read with the pin and digest retained by the authorized product assessment, not from public input.</summary>
    public Task<PinnedEvidenceContradictionReview?> ReadRetainedReviewAsync(
        EvidenceContradictionReporter.EvidencePin authorizedPin, string? recordedDigest,
        bool reviewerMayReadEngineeringCases, CancellationToken ct) =>
        ReadRetainedReviewForProductAsync(authorizedPin, recordedDigest, null, reviewerMayReadEngineeringCases, ct);

    internal async Task<PinnedEvidenceContradictionReview?> ReadRetainedReviewForProductAsync(
        EvidenceContradictionReporter.EvidencePin authorizedPin, string? recordedDigest, string? expectedProduct,
        bool reviewerMayReadEngineeringCases, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(authorizedPin);
        ct.ThrowIfCancellationRequested();
        if (artifacts is null)
            return null;

        var pinned = await artifacts.TryReadAsync(authorizedPin, recordedDigest, ct).ConfigureAwait(false);
        if (expectedProduct is not null && !string.Equals(pinned?.Product, expectedProduct, StringComparison.Ordinal))
            return null;

        return await reporter.ReadPinnedReviewAsync(pinned, authorizedPin, reviewerMayReadEngineeringCases, ct)
            .ConfigureAwait(false);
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
