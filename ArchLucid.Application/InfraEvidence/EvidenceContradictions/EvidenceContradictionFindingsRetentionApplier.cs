using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Findings;

namespace ArchLucid.Application.InfraEvidence.EvidenceContradictions;

/// <summary>Runs queued AssessAndRetain work and attaches retained pins while the snapshot is briefly unsealed.</summary>
public sealed class EvidenceContradictionFindingsRetentionApplier(EvidenceContradictionWorkflow workflow)
    : IEvidenceContradictionFindingsRetentionApplier
{
    public async Task ApplyQueuedRetentionAsync(
        FindingsSnapshot snapshot,
        FindingAnalysisContext? analysisContext,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        if (analysisContext?.HeldCheckLedger is not HeldCheckLedger ledger)
            return;

        IReadOnlyList<object> queued = ledger.DrainEvidenceContradictionRetentionWork();

        if (queued.Count == 0)
            return;

        FindingsSnapshotGenerationStatus previousStatus = snapshot.GenerationStatus;
        snapshot.GenerationStatus = FindingsSnapshotGenerationStatus.Generating;

        try
        {
            foreach (object boxed in queued)
            {
                if (boxed is not EvidenceContradictionRetentionWorkItem work)
                    continue;

                cancellationToken.ThrowIfCancellationRequested();

                var assessment = await workflow.AssessAndRetainAsync(
                    work.Request,
                    work.Evidence,
                    work.PlausibleSeverity,
                    work.Materiality,
                    work.Pin,
                    cancellationToken).ConfigureAwait(false);

                if (assessment.Report is not EvidenceContradictionReport report || assessment.RecordedDigest is not string digest)
                    continue;

                EvidenceContradictionReporter.ApplyToUnsealedFindings(snapshot, report, work.Pin, digest);
            }
        }
        finally
        {
            snapshot.GenerationStatus = previousStatus;
        }
    }
}