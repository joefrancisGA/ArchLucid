using ArchLucid.Contracts.Analysis;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Serialization;

namespace ArchLucid.Core.Analysis;

/// <summary>Maps sealed engine evidence into bounded coverage without changing commit policy.</summary>
public static class AuthorityAnalysisCoverage
{
    public const string EvidenceConflictReasonCode = "unresolved_evidence_conflict";
    public const string EvidenceConflictMessage =
        "Recorded evidence conflicts remain unresolved. Resolve the conflicts before making an authoritative conclusion.";

    public const string ScopedContradictionFindingType = "EvidenceContradiction";
    public const string ScopedContradictionRuleId = "unresolved-evidence-contradiction";

    public const string MergeConflictFindingType = "FindingMergeConflict";
    public const string ResolvedMergeConflictFindingType = "FindingMergeConflictResolved";
    public const string MergeConflictEngineType = "finding-merge-conflict";

    // Either channel can outlive the other in projections of older snapshots. Do not use severity,
    // muting, ordinary review/disposition status, or the selected display member as proof of resolution.
    public static bool HasUnresolvedEvidenceConflict(FindingsSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        return snapshot.Findings.Exists(IsUnresolvedMergeConflictRow)
            || snapshot.ChecklistCoverage.Exists(static finding => IsUnresolvedMergeConflictRow(finding)
                || (finding?.FindingType == ScopedContradictionFindingType
                    && finding.PolicyRuleId == ScopedContradictionRuleId))
            || (snapshot.ResourceCoverage is { Schema: 1, EvidenceArtifactId: var artifact, Rows: { } rows }
                && artifact != Guid.Empty && rows.Any(static row => row?.Reason == EvidenceConflictReasonCode))
            || snapshot.EngineFailures.Exists(static failure =>
                string.Equals(failure?.EngineType, MergeConflictEngineType, StringComparison.Ordinal));
    }

    public static bool IsMergeConflictTriageRow(Finding? finding) =>
        finding?.FindingType is MergeConflictFindingType or ResolvedMergeConflictFindingType;

    public const string MergeConflictResolutionActionProperty = "findingMerge.resolutionAction";

    public static bool IsUnresolvedMergeConflictRow(Finding? finding)
    {
        if (finding?.FindingType == MergeConflictFindingType)
            return true;

        if (finding?.FindingType != ResolvedMergeConflictFindingType)
            return false;

        // A prior KeepBoth action (or absent receipt) did not select a supported assertion.
        return finding.Properties is null
            || !finding.Properties.TryGetValue(MergeConflictResolutionActionProperty, out string? action)
            || action is not (nameof(FindingMergeConflictResolutionAction.AcceptPrimary)
                or nameof(FindingMergeConflictResolutionAction.AcceptAlternate));
    }

    public static bool HasCommitBlockingFailures(FindingsSnapshot snapshot) =>
        HasUnresolvedEvidenceConflict(snapshot)
        || FindingEngineFailureCommitClassifier.HasCommitBlockingFailures(snapshot.EngineFailures);

    public static bool IsPartiallyComplete(FindingsSnapshot snapshot) =>
        snapshot.GenerationStatus == FindingsSnapshotGenerationStatus.PartiallyComplete
        || (snapshot.GenerationStatus == FindingsSnapshotGenerationStatus.Complete && snapshot.EngineFailures.Count > 0);

    public static bool IsUnsealedOrFailed(FindingsSnapshot snapshot) =>
        snapshot.GenerationStatus is FindingsSnapshotGenerationStatus.Generating or FindingsSnapshotGenerationStatus.Failed;

    public static AnalysisCoverageSummary Evaluate(FindingsSnapshot? snapshot, string? runStatus = null)
    {
        const string stage = "finding_engines";

        if (snapshot is null)
        {
            string missingState = DefinedEnum.TryParse(runStatus, ignoreCase: true, out ArchitectureRunStatus lifecycle)
                ? lifecycle switch
                {
                    ArchitectureRunStatus.Created or ArchitectureRunStatus.TasksGenerated or
                        ArchitectureRunStatus.WaitingForResults or ArchitectureRunStatus.ReadyForCommit or
                        ArchitectureRunStatus.Retrying => AnalysisCoverageStates.Pending,
                    ArchitectureRunStatus.Failed or ArchitectureRunStatus.FailedPartial => AnalysisCoverageStates.Failed,
                    ArchitectureRunStatus.PartiallyCompleted or ArchitectureRunStatus.ExecutionCompletedQualityRejected =>
                        AnalysisCoverageStates.Incomplete,
                    _ => AnalysisCoverageStates.Unknown,
                }
                : AnalysisCoverageStates.Unknown;

            return new AnalysisCoverageSummary
            {
                Scope = "authority_findings",
                State = missingState,
                ReasonCodes = ["findings_snapshot_missing"],
                MissingSources = [stage],
                Stages = [new(stage, missingState)],
            };
        }

        bool unresolvedConflict = HasUnresolvedEvidenceConflict(snapshot);
        bool blockingEngine = FindingEngineFailureCommitClassifier.HasCommitBlockingFailures(snapshot.EngineFailures);
        bool blocking = unresolvedConflict || blockingEngine;
        string? comparison = snapshot.RequirementComparisonRecovery;
        string comparisonState = comparison switch
        {
            RequirementComparisonRecoveryCodes.NoFindings or RequirementComparisonRecoveryCodes.WithFindings
                or RequirementComparisonRecoveryCodes.RecoveredNoFindings or RequirementComparisonRecoveryCodes.RecoveredWithFindings
                => AnalysisCoverageStates.Complete,
            RequirementComparisonRecoveryCodes.RetryExhausted or RequirementComparisonRecoveryCodes.RetryStopped
                => AnalysisCoverageStates.Failed,
            _ => AnalysisCoverageStates.Unknown,
        };
        string recovery = comparison switch
        {
            RequirementComparisonRecoveryCodes.RecoveredNoFindings or RequirementComparisonRecoveryCodes.RecoveredWithFindings => "recovered",
            RequirementComparisonRecoveryCodes.RetryExhausted => "retry_exhausted",
            RequirementComparisonRecoveryCodes.RetryStopped => "retry_stopped",
            _ when comparisonState == AnalysisCoverageStates.Complete => "completed",
            _ => AnalysisCoverageStates.Unknown,
        };
        string engineState = snapshot.GenerationStatus switch
        {
            FindingsSnapshotGenerationStatus.Generating => AnalysisCoverageStates.Pending,
            FindingsSnapshotGenerationStatus.Failed => AnalysisCoverageStates.Failed,
            _ when unresolvedConflict || IsPartiallyComplete(snapshot) => AnalysisCoverageStates.Incomplete,
            FindingsSnapshotGenerationStatus.Complete when snapshot.HasRecordedGenerationStatus && !snapshot.CoverageOutputUnavailable => AnalysisCoverageStates.Complete,
            _ => AnalysisCoverageStates.Unknown,
        };
        List<string> reasons = [];
        List<string> missing = [];

        if (unresolvedConflict)
            reasons.Add(EvidenceConflictReasonCode);

        if (engineState != AnalysisCoverageStates.Complete)
        {
            if (!unresolvedConflict || engineState != AnalysisCoverageStates.Incomplete
                || snapshot.EngineFailures.Exists(static failure => failure is not null
                    && !string.Equals(failure.EngineType, MergeConflictEngineType, StringComparison.Ordinal)))
                reasons.Add(engineState switch
                {
                    AnalysisCoverageStates.Pending => "findings_pending",
                    AnalysisCoverageStates.Failed => "findings_failed",
                    AnalysisCoverageStates.Incomplete when blockingEngine => "required_engines_failed",
                    AnalysisCoverageStates.Incomplete when snapshot.EngineFailures.Count > 0 => "advisory_engines_failed",
                    AnalysisCoverageStates.Incomplete => "engine_coverage_incomplete",
                    _ when snapshot.CoverageOutputUnavailable => "findings_output_missing",
                    _ => "generation_status_unverified",
                });

            missing.Add(stage);
        }

        if (comparisonState == AnalysisCoverageStates.Failed)
        {
            reasons.Add(recovery);
            missing.Add("requirement_comparison");
        }

        var resourceCoverage = snapshot.ResourceCoverage is { Schema: 1 } detail ? detail : null;
        bool resourceGap = snapshot.ResourceAnalysisCoverageIncomplete
            || resourceCoverage is { State: not (AnalysisCoverageStates.Complete or AnalysisCoverageStates.NotApplicable) };

        if (resourceGap)
        {
            reasons.Add("resource_analysis_coverage_incomplete");
            missing.Add("resource_analysis");
        }

        string state = engineState == AnalysisCoverageStates.Complete &&
            (comparisonState == AnalysisCoverageStates.Failed || resourceGap)
            ? AnalysisCoverageStates.Incomplete : engineState;
        List<AnalysisStageCoverage> stages = [new(stage, engineState), new("requirement_comparison", comparisonState)];

        stages.Add(new("resource_analysis", resourceCoverage?.State
            ?? (resourceGap ? AnalysisCoverageStates.Incomplete : AnalysisCoverageStates.Unknown)));
        return new AnalysisCoverageSummary
        {
            Scope = "authority_findings",
            State = state,
            // The finding record describes the evaluated input snapshot, never the current environment.
            Freshness = snapshot.CreatedUtc == default ? AnalysisCoverageStates.Unknown : "historical",
            EvidenceAsOfUtc = snapshot.CreatedUtc == default ? null : snapshot.CreatedUtc,
            Recovery = recovery,
            AdvisoryOnlyDegradation = IsPartiallyComplete(snapshot) && !blocking && snapshot.EngineFailures.Count > 0
                && comparisonState != AnalysisCoverageStates.Failed,
            ReasonCodes = reasons,
            MissingSources = missing,
            Stages = stages,
            ResourceCoverage = resourceCoverage,
        };
    }
}
