using ArchLucid.Contracts.Common;
using ArchLucid.Decisioning.Governance.PolicyPacks;

using static ArchLucid.Core.InfraEvidence.AnalyticalCapabilities.AnalyticalCapability;

namespace ArchLucid.Application.Findings;

/// <summary>Versioned capability metadata for the audited subset of the Azure baseline classifier.</summary>
public static class AzureInventoryBaselineAnalyticalCapability
{
    internal const string StorageBlobObservationSource = "azure.storage-blob-public-access-observed";

    public static EvidenceSchema ExtractorResourcesSchema => new("azure-extractor-resources", 1);

    internal static Declaration Describe() => new(ContractVersion,
        new(new(Product.ArchLucid, AzureInventorySecurityBaselineFindingEngine.RegisteredEngineType), 1),
        ExtractorResourcesSchema,
        [
            RuleFor("Microsoft.Storage/storageAccounts", "data-protection",
                ["allowBlobPublicAccess"], StorageBlobObservationSource),
            RuleFor("Microsoft.EventGrid/topics", "event-grid-local-authentication",
                ["disableLocalAuth", "properties.disableLocalAuth"], "azure.event-grid-local-auth-observed"),
            RuleFor("Microsoft.EventGrid/domains", "event-grid-local-authentication",
                ["disableLocalAuth", "properties.disableLocalAuth"], "azure.event-grid-local-auth-observed"),
        ]);

    /// <summary>Project the existing effective policy gate, not the presence of a generic tenant policy.</summary>
    public static Observations WithEffectivePolicy(string dimension, IReadOnlySet<string>? activeRuleIds,
        IReadOnlyDictionary<string, bool> verifiedEvidence)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dimension);
        ArgumentNullException.ThrowIfNull(verifiedEvidence);
        string theme = dimension.ToLowerInvariant();
        Dictionary<string, bool> facts = new(StringComparer.Ordinal);

        if (activeRuleIds is not null)
            facts.Add(PolicyFact(theme), DeclarationSignalPolicyGate.ShouldEmitTheme(theme, activeRuleIds));

        return new(facts, verifiedEvidence);
    }

    private static Rule RuleFor(string resourceType, string dimension, string[] properties, string observation) =>
        new(CloudProvider.Azure, resourceType, dimension, properties,
            [new(["azure.scoped-inventory-resource"]), new([observation])],
            [new(PolicyFact(dimension), true)]);

    private static string PolicyFact(string dimension) => $"policy.{dimension}.active";
}
