namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

public sealed record MaliciousDependencyPreInstallDecision(
    string Ecosystem,
    string Package,
    string Version,
    string Decision,
    string AdvisoryId,
    string Reason);

public sealed record MaliciousDependencyPreInstallGateResult(
    string Mode,
    bool DataUnavailable,
    IReadOnlyList<MaliciousDependencyPreInstallDecision> Decisions);
