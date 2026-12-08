using ArchLucid.Contracts.Common;
using ArchLucid.Decisioning.Governance.PolicyPacks;

using static ArchLucid.Core.InfraEvidence.AnalyticalCapabilities.AnalyticalCapability;

namespace ArchLucid.Application.Findings;

/// <summary>Versioned capability metadata for the audited subset of the Azure baseline classifier.</summary>
public static class AzureInventoryBaselineAnalyticalCapability
{
    internal const string StorageBlobObservationSource = "azure.storage-blob-public-access-observed";
    internal const string EventGridLocalAuthObservationSource = "azure.event-grid-local-auth-observed";
    internal const string EventGridSubscriptionCollectionObservationSource =
        "azure.event-grid-subscription-collection-observed";
    internal const string ApimCredentialPostureObservationSource = "azure.apim-credential-posture-observed";
    internal const string MachineLearningWorkspaceNetworkIsolationObservationSource =
        "azure.machine-learning-workspace-network-isolation-observed";

    public static EvidenceSchema ExtractorResourcesSchema => new("azure-extractor-resources", 1);

    internal static Declaration Describe() => new(ContractVersion,
        new(new(Product.ArchLucid, AzureInventorySecurityBaselineFindingEngine.RegisteredEngineType), 2),
        ExtractorResourcesSchema,
        [
            RuleFor("Microsoft.Storage/storageAccounts", "data-protection",
                ["allowBlobPublicAccess"], StorageBlobObservationSource),
            RuleFor("Microsoft.EventGrid/topics", "event-grid-local-authentication",
                ["disableLocalAuth", "properties.disableLocalAuth"],
                EventGridLocalAuthObservationSource,
                EventGridSubscriptionCollectionObservationSource),
            RuleFor("Microsoft.EventGrid/domains", "event-grid-local-authentication",
                ["disableLocalAuth", "properties.disableLocalAuth"],
                EventGridLocalAuthObservationSource,
                EventGridSubscriptionCollectionObservationSource),
            RuleFor("Microsoft.ApiManagement/service", "api-management-credential-posture",
                ["publicNetworkAccess", "virtualNetworkType", "identity", "namedValues"], ApimCredentialPostureObservationSource),
            RuleFor("Microsoft.MachineLearningServices/workspaces", "network-isolation",
                ["publicNetworkAccess", "managedNetwork", "identity", "privateEndpointConnections"],
                MachineLearningWorkspaceNetworkIsolationObservationSource),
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

    private static Rule RuleFor(string resourceType, string dimension, string[] properties, params string[] observations)
    {
        List<EvidenceGroup> evidence =
        [
            new(["azure.scoped-inventory-resource"]),
        ];
        evidence.AddRange(observations.Select(static observation => new EvidenceGroup([observation])));

        return new(CloudProvider.Azure, resourceType, dimension, properties, evidence,
            [new(PolicyFact(dimension), true)]);
    }

    private static string PolicyFact(string dimension) => $"policy.{dimension}.active";
}
