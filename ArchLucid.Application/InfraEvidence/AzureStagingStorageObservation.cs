using ArchLucid.Contracts.Common;
using ArchLucid.Core.Findings;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.InfraEvidence.AnalyticalCapabilities;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>Capability for an advisory comparison of two verified Azure control-plane receipts in staging.</summary>
public static class AzureStagingStorageObservation
{
    public const string GraphSource = "azure.staging.storage-resource-graph";
    public const string ArmSource = "azure.staging.storage-arm-readback";
    public static TimeSpan ReceiptLifetime => TimeSpan.FromMinutes(2);

    private const string ResourceType = "Microsoft.Storage/storageAccounts";
    private const string GraphVerified = "staging.resource-graph-receipt-verified";
    private const string ArmVerified = "staging.arm-readback-receipt-verified";
    private static readonly AnalyticalCapability.EngineRelease Release =
        new(new(AnalyticalCapability.Product.ArchLucid, "staging-storage-observation"), 1);
    private static readonly Guid Build = typeof(AzureStagingStorageObservation).Module.ModuleVersionId;

    public static AnalyticalCapability.EvidenceSchema Schema { get; } = new("azure-staging-storage-observation", 1);
    public static EvidenceAuthority.Claim Claim { get; } = new(CloudProvider.Azure, ResourceType,
        DeclarationSecurityPropertyLogicalNames.AllowBlobPublicAccess, EvidenceAuthority.AssertionState.Observed,
        EvidenceAuthority.EvidencePlane.ControlPlane);

    internal static AnalyticalCapability.Registration Registration { get; } =
        new(new(Release, Build), new(AnalyticalCapability.ContractVersion, Release, Schema,
            [new(CloudProvider.Azure, ResourceType, "observation-comparison", [Claim.Property],
                [new([GraphVerified, ArmVerified])], [])]));

    internal static IEnumerable<EvidenceAuthority.SourceRule> SourceRules => new[] { GraphSource, ArmSource }
        .Select(source => new EvidenceAuthority.SourceRule(Claim, source, Schema, ProvenanceKind.ObservedFact,
            1, new DateTimeOffset(2026, 12, 5, 0, 0, 0, TimeSpan.Zero), null, ReceiptLifetime));

    // Call only after both receipts have been independently authenticated and bound to this comparison.
    public static EvidenceAuthority.Query BindVerifiedReceipts(ResourceAnalysisCoverage.Binding binding,
        Guid resource, DateTimeOffset asOf) =>
        new(AzureEvidenceAuthorityPolicy.Revision, binding, resource, Claim, asOf,
            new(Release, Claim.Provider, ResourceType, "observation-comparison", Schema, Build),
            new(binding, resource, new(new Dictionary<string, bool>(), new Dictionary<string, bool>
            {
                [GraphVerified] = true,
                [ArmVerified] = true,
            })));
}
