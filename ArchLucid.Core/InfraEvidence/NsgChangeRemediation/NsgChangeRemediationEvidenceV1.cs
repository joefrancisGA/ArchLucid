namespace ArchLucid.Core.InfraEvidence.NsgChangeRemediation;

/// <summary>Fixture- and metadata-shaped evidence for NSG change verification (no live Azure calls).</summary>
public sealed class NsgChangeRemediationEvidenceV1
{
    public const string SupplementalMetadataKey = "nsgChangeRemediation.supplementalEvidence.v1";

    /// <summary>Inventory readback shows the expected deny rule on the tested attachment.</summary>
    public bool? DenyRuleReadBackMatchesExpected
    {
        get;
        init;
    }

    /// <summary>Trusted post-change test shows a new connection to the tested path is denied.</summary>
    public bool? FreshConnectionBlockedOnTestedPath
    {
        get;
        init;
    }

    /// <summary>Declared scope for session-containment review (subscription, NSG, rule, ports, etc.).</summary>
    public string? DeclaredSessionScopeSummary
    {
        get;
        init;
    }

    /// <summary>Trusted telemetry covers every session in <see cref="DeclaredSessionScopeSummary"/>.</summary>
    public bool? TrustedEvidenceAccountsForAllSessionsInScope
    {
        get;
        init;
    }

    /// <summary>At least one in-scope session remained active after the rule change.</summary>
    public bool? InScopeSessionRemainsActiveAfterChange
    {
        get;
        init;
    }

    /// <summary>Silence, partial flow telemetry, or a single ended session without full scope coverage.</summary>
    public bool PartialOrInsufficientSessionTelemetry
    {
        get;
        init;
    }
}