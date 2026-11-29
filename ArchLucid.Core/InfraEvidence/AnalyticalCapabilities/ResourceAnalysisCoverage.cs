using ArchLucid.Contracts.Common;
using ArchLucid.Core.Analysis;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Core.InfraEvidence.AnalyticalCapabilities;

/// <summary>Resource-specific execution proof and coverage for an already authorized, pinned inventory.</summary>
public static class ResourceAnalysisCoverage
{
    public enum Capture { Unknown, Complete, Partial, Failed }
    public enum Execution { Unrecorded, Skipped, Completed, Partial, Failed, TimedOut }
    public enum EvidenceGap { None, PermissionDenied, IncompleteCollection, InvalidInput }
    public enum State { Unknown, Unsupported, NotApplicable, Partial, Failed, EvaluatedWithFindings, EvaluatedWithoutFindings }
    public enum Reason
    {
        ScopeMismatch, AmbiguousInventoryIdentity, AmbiguousReceipt, InvalidOrUnboundReceipt,
        CapabilityUnsupported, ExplicitExclusion, ApplicabilityUnknown, MissingEvidence, UnknownEvidence,
        PermissionDenied, IncompleteCollection, InvalidInput, NotRun, Skipped, ExecutionPartial, ExecutionFailed,
        TimedOut, VerifiedEvaluation, UnresolvedEvidenceConflict,
    }

    public sealed record Binding(ProjectSnapshotScopeKey Scope, string EvidenceFingerprint);
    public sealed record Resource(string Id, string Type, string? Name = null);

    // Scope and artifact pin apply both to inventory and to every execution receipt.
    public sealed record Inventory(Binding Binding, Capture Capture, IReadOnlyList<Resource> Resources);
    public sealed record Engine(AnalyticalCapability.EngineRelease Release, CloudProvider Provider,
        AnalyticalCapability.EvidenceSchema? Schema, Guid? ModuleBuildId);
    public sealed record Receipt(Binding Binding, Engine Engine, string ResourceId, string Dimension,
        AnalyticalCapability.Observations? Observations, Execution Execution, int? FindingCount,
        EvidenceGap Gap = EvidenceGap.None);
    public sealed record Cell(Resource Resource, string? Dimension, State State, Reason Reason, int? FindingCount,
        AnalyticalCapability.Deployment? Deployment);
    public sealed record Report(Binding? Pin, Capture Capture, IReadOnlyList<Cell> Cells, bool TrustworthyScope)
    {
        public string CoverageState => !TrustworthyScope || Capture == ResourceAnalysisCoverage.Capture.Failed || Cells.Any(c => c.State == State.Failed)
            ? AnalysisCoverageStates.Failed
            : Capture == ResourceAnalysisCoverage.Capture.Partial || Cells.Any(c => c.State is State.Unknown or State.Unsupported or State.Partial)
                ? AnalysisCoverageStates.Incomplete
                : Capture != ResourceAnalysisCoverage.Capture.Complete || Cells.Count == 0
                    ? AnalysisCoverageStates.Unknown
                    : Cells.All(c => c.State == State.NotApplicable)
                        ? AnalysisCoverageStates.NotApplicable : AnalysisCoverageStates.Complete;
        public bool HasGap => CoverageState is not (AnalysisCoverageStates.Complete or AnalysisCoverageStates.NotApplicable);
        public bool CanAssertAbsence => CoverageState == AnalysisCoverageStates.Complete
            && Cells.Any(c => c.State == State.EvaluatedWithoutFindings) && Cells.All(c => c.FindingCount.GetValueOrDefault() == 0);
    }
}
