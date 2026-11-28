using ArchLucid.Core.Scoping;

namespace ArchLucid.Core.Analysis.HistoricalImpact;

/// <summary>Inputs for a read-only impact query. Pins and links carry the provenance verifier's evidence status.</summary>
public static class HistoricalLineage
{
    public enum ComponentKind { Component, Algorithm, Configuration, Policy }
    public enum RecordKind { StageOutput, Finding, Assessment, NegativeConclusion }

    public enum ImpactState
    {
        DemonstrablyUnaffected,
        UnknownLineage,
        PotentiallyAffected,
        ConfirmedExposure,
    }

    public sealed record ComponentIdentity(ComponentKind Kind, string ComponentId);

    public sealed record ComponentPin(ComponentKind Kind, string ComponentId, string? Version, string? Sha256, bool Verified);
    public sealed record InputLink(string RecordId, bool Verified);

    public sealed record Entry(ProjectScopeKey Scope, string RecordId, RecordKind Kind, bool Complete,
        IReadOnlyList<ComponentPin> Components, IReadOnlyList<InputLink> Inputs,
        IReadOnlyList<ComponentIdentity>? CompleteFor = null);

    /// <summary>Exact historical witnesses for a confirmed defect, not a comparison against the latest version.</summary>
    public sealed record Defect(ComponentKind Kind, string ComponentId, IReadOnlyCollection<string> Versions,
        IReadOnlyCollection<string> Sha256Digests);

    /// <summary>Confirms dependency exposure, never that a historical assessment conclusion was incorrect.</summary>
    public sealed record Impact(string RecordId, RecordKind Kind, ImpactState State, string? WitnessRecordId);
}
