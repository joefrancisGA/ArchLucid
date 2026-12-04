using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Analysis;
using ArchLucid.Core.Diagnostics;
using ArchLucid.Core.Findings;
using ArchLucid.Decisioning.Findings;
using Microsoft.Extensions.Logging;

namespace ArchLucid.Decisioning.Services.Findings;

public sealed partial class FindingsSnapshotEmitStage(ILogger<FindingsSnapshotEmitStage> logger)
    : IFindingsSnapshotEmitStage
{
    private readonly ILogger<FindingsSnapshotEmitStage> _logger =
        logger ?? throw new ArgumentNullException(nameof(logger));

    public Task<FindingsSnapshot> ExecuteAsync(FindingsStageContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (context.Snapshot is null)
            throw new InvalidOperationException("Findings snapshot was not built before emit stage.");

        FindingsSnapshot snapshot = context.Snapshot;

        snapshot.RequirementComparisonRecovery = context.RequirementComparisonRecovery;
        ApplyHeldCheckLedger(context, snapshot);
        snapshot.ResourceAnalysisCoverageIncomplete = context.AnalysisContext?.HeldCheckLedger?.HasResourceCoverageGap == true
            || snapshot.InsightDensityCuration?.HeldCheckLedgerEntries.Any(entry => entry.InputCode == HeldCheckInputCode.AzureInventoryZip
                && entry.EngineTypes.Any(engine => string.Equals(engine, "azure-inventory-security-baseline", StringComparison.OrdinalIgnoreCase))) == true;
        snapshot.ResourceCoverage = context.AnalysisContext?.HeldCheckLedger?.ResourceCoverage;
        ApplyRecordedResourceContradictions(context, snapshot);
        ApplyProseAssumptionRegister(context, snapshot);
        ApplyProseAssumptionHeldCheckAsks(context, snapshot);

        FindingsSnapshotMigrator.Apply(snapshot);

        snapshot.GenerationStatus = context.EngineFailures.Count switch
        {
            0 => FindingsSnapshotGenerationStatus.Complete,
            _ when context.DedupedFindingsCount > 0 => FindingsSnapshotGenerationStatus.PartiallyComplete,
            _ => FindingsSnapshotGenerationStatus.Failed,
        };

        if (context.EngineFailures.Count > 0 && context.SuccessfulEngineInvocations > 0)
        {
            ArchLucidInstrumentation.RecordFindingsEnginePartialFailure();
            LogPartialEngineFailures(context.RunId, context.EngineFailures.Count);
        }

        LogSnapshotBuilt(
            context.RunId,
            snapshot.FindingsSnapshotId,
            snapshot.Findings.Count,
            snapshot.SchemaVersion);

        return Task.FromResult(snapshot);
    }

    private static void ApplyRecordedResourceContradictions(FindingsStageContext context, FindingsSnapshot snapshot)
    {
        var batch = context.AnalysisContext?.HeldCheckLedger?.ResourceContradictions;
        if (batch is null || (snapshot.HasRecordedGenerationStatus && snapshot.GenerationStatus != FindingsSnapshotGenerationStatus.Generating)
            || batch.RunId == Guid.Empty || batch.RunId != context.RunId || batch.RunId != snapshot.RunId
            || batch.ContextSnapshotId == Guid.Empty || batch.ContextSnapshotId != context.ContextSnapshotId
            || batch.ContextSnapshotId != snapshot.ContextSnapshotId || batch.EvidenceArtifactId == Guid.Empty
            || batch.EvidenceArtifactId != snapshot.ResourceCoverage?.EvidenceArtifactId)
            return;

        HashSet<string> existing = snapshot.ChecklistCoverage.Select(finding => finding.FindingId).ToHashSet(StringComparer.Ordinal);
        foreach (var note in batch.Notes)
        {
            if (note.FindingType == AuthorityAnalysisCoverage.ScopedContradictionFindingType
                && note.PolicyRuleId == AuthorityAnalysisCoverage.ScopedContradictionRuleId
                && note.Classification == FindingClassification.ChecklistCoverage
                && note.EnforcementTier == FindingEnforcementTier.Advisory && existing.Add(note.FindingId))
                snapshot.ChecklistCoverage.Add(note);
        }
    }

    private static void ApplyHeldCheckLedger(FindingsStageContext context, FindingsSnapshot snapshot)
    {
        IReadOnlyList<HeldCheckLedgerRollupEntry>? rollup =
            context.AnalysisContext?.HeldCheckLedger?.BuildRollup();

        if (rollup is null || rollup.Count == 0)
        {
            return;
        }

        snapshot.InsightDensityCuration ??= new InsightDensityCurationSummary();
        snapshot.InsightDensityCuration.HeldCheckLedgerEntries = rollup.ToList();
    }

    private static void ApplyProseAssumptionRegister(FindingsStageContext context, FindingsSnapshot snapshot)
    {
        if (context.ProseAssumptionRegisterEntries.Count == 0)
            return;

        snapshot.InsightDensityCuration ??= new InsightDensityCurationSummary();
        snapshot.InsightDensityCuration.ProseAssumptionRegisterEntries = context.ProseAssumptionRegisterEntries.ToList();
    }

    private static void ApplyProseAssumptionHeldCheckAsks(FindingsStageContext context, FindingsSnapshot snapshot)
    {
        IReadOnlyList<HeldCheckLedgerRollupEntry> ledgerEntries =
            snapshot.InsightDensityCuration?.HeldCheckLedgerEntries
            ?? context.AnalysisContext?.HeldCheckLedger?.BuildRollup()
            ?? [];

        IReadOnlyList<ProseAssumptionRegisterEntry> registerEntries =
            snapshot.InsightDensityCuration?.ProseAssumptionRegisterEntries
            ?? context.ProseAssumptionRegisterEntries;

        if (registerEntries.Count == 0)
        {
            return;
        }

        IReadOnlyList<ProseAssumptionHeldCheckAsk> asks = ProseAssumptionHeldCheckAskBuilder.Build(
            registerEntries,
            ledgerEntries,
            new InsightDensityGateOptions());

        if (asks.Count == 0)
        {
            return;
        }

        snapshot.InsightDensityCuration ??= new InsightDensityCurationSummary();
        snapshot.InsightDensityCuration.ProseAssumptionHeldCheckAsks = asks.ToList();
    }

    [LoggerMessage(
        EventId = 3,
        Level = LogLevel.Information,
        Message =
            "Findings snapshot built: RunId={RunId} FindingsSnapshotId={SnapshotId} TotalFindings={Total} SchemaVersion={SchemaVersion}")]
    private partial void LogSnapshotBuilt(Guid runId, Guid snapshotId, int total, int schemaVersion);

    [LoggerMessage(
        EventId = 4,
        Level = LogLevel.Warning,
        Message = "Findings snapshot built with engine failures: RunId={RunId} FailedEngineCount={FailedEngineCount}")]
    private partial void LogPartialEngineFailures(Guid runId, int failedEngineCount);
}
