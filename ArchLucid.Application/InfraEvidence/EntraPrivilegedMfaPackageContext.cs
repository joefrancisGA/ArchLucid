namespace ArchLucid.Application.InfraEvidence;

/// <summary>Offline Entra exports used by <see cref="EntraPrivilegedMfaEvidenceReview"/> (FND-100).</summary>
public sealed class EntraPrivilegedMfaPackageContext(
    bool directoryRoleAssignmentsCollected,
    bool conditionalAccessPoliciesCollected,
    string? conditionalAccessPoliciesJson)
{
    public bool DirectoryRoleAssignmentsCollected { get; } = directoryRoleAssignmentsCollected;

    public bool ConditionalAccessPoliciesCollected { get; } = conditionalAccessPoliciesCollected;

    public string? ConditionalAccessPoliciesJson { get; } = conditionalAccessPoliciesJson;

    public static EntraPrivilegedMfaPackageContext Empty { get; } = new(false, false, null);
}