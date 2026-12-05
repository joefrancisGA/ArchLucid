using ArchLucid.Application.Findings;
using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Contracts.Common;
using ArchLucid.Core.Findings;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.InfraEvidence.AnalyticalCapabilities;

using static ArchLucid.Core.InfraEvidence.AnalyticalCapabilities.EvidenceAuthority;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>Audited Azure inventory source contracts. These do not establish effective access.</summary>
public static class AzureEvidenceAuthorityPolicy
{
    public const int Revision = 1;

    public static EvidenceAuthorityRegistry Create(AnalyticalCapabilityRegistry capabilities) =>
        new(capabilities, Revision, BaselineRules());

    public static EvidenceAuthorityRegistry CreateWithStagingStorageObservation(AnalyticalCapabilityRegistry capabilities) =>
        new(new AnalyticalCapabilityRegistry(capabilities.Registrations.Append(AzureStagingStorageObservation.Registration)),
            Revision, BaselineRules().Concat(AzureStagingStorageObservation.SourceRules));

    private static SourceRule[] BaselineRules()
    {
        var startsAt = new DateTimeOffset(2026, 11, 29, 0, 0, 0, TimeSpan.Zero);
        var maxAge = TimeSpan.FromDays(1);

        return
        [
            new(ObservedControlPlane("Microsoft.Storage/storageAccounts", DeclarationSecurityPropertyLogicalNames.AllowBlobPublicAccess),
                AzureInventoryBaselineAnalyticalCapability.StorageBlobObservationSource,
                AzureInventoryBaselineAnalyticalCapability.ExtractorResourcesSchema,
                ProvenanceKind.ObservedFact, 1, startsAt, null, maxAge),
            new(ObservedControlPlane("Microsoft.Storage/storageAccounts", DeclarationSecurityPropertyLogicalNames.PublicNetworkAccess),
                FourRealityDriftAnalyticalCapability.PublicNetworkObservationSource,
                FourRealityDriftAnalyticalCapability.InventorySnapshotSchema,
                ProvenanceKind.ObservedFact, 1, startsAt, null, maxAge),
            new(ObservedControlPlane("Microsoft.Sql/servers", DeclarationSecurityPropertyLogicalNames.PublicNetworkAccess),
                FourRealityDriftAnalyticalCapability.PublicNetworkObservationSource,
                FourRealityDriftAnalyticalCapability.InventorySnapshotSchema,
                ProvenanceKind.ObservedFact, 1, startsAt, null, maxAge),
        ];
    }

    private static Claim ObservedControlPlane(string resourceType, string property) =>
        new(CloudProvider.Azure, resourceType, property, AssertionState.Observed, EvidencePlane.ControlPlane);
}
