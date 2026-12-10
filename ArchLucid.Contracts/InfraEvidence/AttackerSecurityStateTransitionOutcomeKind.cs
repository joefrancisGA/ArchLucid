namespace ArchLucid.Contracts.InfraEvidence;

/// <summary>FND-152 — per-transition evaluation outcome (does not authorize exploitation).</summary>
public static class AttackerSecurityStateTransitionOutcomeKind
{
    public const string Supported = "supported";

    public const string Unsupported = "unsupported";

    public const string Contradicted = "contradicted";

    public const string Unverified = "unverified";
}