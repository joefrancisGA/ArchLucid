namespace ArchLucid.Core.InfraEvidence.NsgChangeRemediation;

public static class NsgSessionContainmentClosureDenialCodes
{
    public const string SessionContainmentUnknown = "nsg-session-containment-unknown";

    public const string SessionStillActive = "nsg-in-scope-session-still-active";

    public const string InsufficientSessionTelemetry = "nsg-insufficient-session-telemetry";

    public const string RemediationVerificationNotPassed = "nsg-remediation-verification-not-passed";
}