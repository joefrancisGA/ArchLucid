using ArchLucid.Contracts.Common;
using ArchLucid.Core.InfraEvidence;

using static ArchLucid.Core.InfraEvidence.AnalyticalCapabilities.AnalyticalCapability;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

/// <summary>Audited capability for defensive comparison of observed public access with intended or historical posture.</summary>
public static class FourRealityDriftAnalyticalCapability
{
    public const string SourceMembershipFact = "securenow.scoped-drift-source-resource";
    internal const string PublicNetworkObservationSource = "azure.public-network-access-observed";

    public static EvidenceSchema InventorySnapshotSchema => new("azure-stored-inventory", 1);

    internal static Declaration Describe() => new(ContractVersion,
        new(new(Product.SecureNow, SecureNowArchitectConstants.FourRealityDriftControlId), 1),
        InventorySnapshotSchema,
        [RuleFor("Microsoft.Storage/storageAccounts"), RuleFor("Microsoft.Sql/servers")]);

    private static Rule RuleFor(string resourceType) => new(CloudProvider.Azure, resourceType, "network-exposure-drift",
        ["publicNetworkAccess", "properties.publicNetworkAccess", "enablePublicNetworkAccess", "properties.enablePublicNetworkAccess"],
        [
            new(["azure.scoped-inventory-resource"]),
            new([PublicNetworkObservationSource]),
            new(["securenow.declared-access-posture", "securenow.diagram-access-posture", "securenow.historical-access-posture"]),
        ],
        [new(SourceMembershipFact, true)]);
}
