using ArchLucid.Application.InfraEvidence;
using ArchLucid.Core.AzureExtractor;

namespace ArchLucid.Application.Findings;

internal static class EntraPrivilegedMfaPackageContextLoader
{
    public static EntraPrivilegedMfaPackageContext Load(byte[]? packageBytes)
    {
        if (packageBytes is null || packageBytes.Length == 0)
            return EntraPrivilegedMfaPackageContext.Empty;

        string? directoryRoleAssignmentsJson = AzureInventoryZipJsonEntryReader.TryReadEntry(
            packageBytes,
            AzureExtractorPackageZipEntryNames.DirectoryRoleAssignments);

        string? conditionalAccessPoliciesJson = AzureInventoryZipJsonEntryReader.TryReadEntry(
            packageBytes,
            AzureExtractorPackageZipEntryNames.ConditionalAccessPolicies);

        return new(
            directoryRoleAssignmentsJson is not null,
            conditionalAccessPoliciesJson is not null,
            conditionalAccessPoliciesJson);
    }
}