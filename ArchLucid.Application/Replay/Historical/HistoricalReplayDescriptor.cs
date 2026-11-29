namespace ArchLucid.Application.Replay.Historical;

public enum HistoricalReplayProduct { ArchLucid, SecureNow }
public enum HistoricalReplayMode { Reconstruction, RecordedTyped, RecordedRaw }

[Flags]
public enum HistoricalRequiredModes { None = 0, Reconstruction = 1, RecordedTyped = 2, RecordedRaw = 4, All = 7 }

public enum HistoricalCoverage { Unknown, Partial, Complete }
public enum HistoricalStageKind { Deterministic, Model, ExternalTool }
public enum HistoricalAttemptDisposition { Unknown, Accepted, AcceptedWithWarning }
public enum HistoricalArtifactRole
{
    SourceEvidence, GraphSnapshot, EffectivePolicy, ExceptionOrAssetAssertions, Configuration, Executable, RuntimeDependencies,
    AcceptedTypedInput, AcceptedRawResponse, AcceptedPrompt, ExternalToolResult, StageOutput, Checkpoint,
    DecisionTrace, IndependentVerification, HumanDecision, OriginalOutput,
}

public enum HistoricalArtifactAvailability
{
    Unknown, Exact, Derived, Redacted, Truncated, Missing, Expired, Erased, Tampered, Incompatible, AccessDenied, NotChecked,
}

public enum HistoricalReplayReadiness { Ready, Partial, Unavailable, Rejected, LegacyDescriptorUnavailable }

public sealed record HistoricalReplayDescriptor(int Version, HistoricalSourceAnchor Source, DateTimeOffset RecordedUtc,
    HistoricalCoverage SourceCoverage, HistoricalExecutionVersions? Versions,
    IReadOnlyList<HistoricalStagePin> Stages, IReadOnlyList<HistoricalArtifactPin> Artifacts);

/// <summary>Adapter over existing, already authorized immutable artifact reads. Transfers ownership of any returned stream.</summary>
public interface IScopedHistoricalArtifactReader
{
    ValueTask<HistoricalArtifactRead?> OpenReadAsync(HistoricalArtifactIdentity identity, CancellationToken cancellationToken);
}
