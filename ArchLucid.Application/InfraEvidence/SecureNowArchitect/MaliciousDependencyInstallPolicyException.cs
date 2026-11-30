namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

public sealed record MaliciousDependencyInstallPolicyException(
    string Ecosystem,
    string Package,
    string Version,
    DateTimeOffset ValidUntilUtc,
    string ReviewedBy);
