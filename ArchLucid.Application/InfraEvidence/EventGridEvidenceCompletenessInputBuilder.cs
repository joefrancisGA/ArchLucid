using ArchLucid.ArtifactSynthesis.Classifiers;
using ArchLucid.Core.AzureExtractor;
using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>Maps inventory JSON and companion Event Grid rows into FND-099 review inputs.</summary>
public static class EventGridEvidenceCompletenessInputBuilder
{
    public static EventGridEvidenceCompletenessInput BuildForPublisher(
        string resourceId,
        AzureInventorySecurityBaselineClassifier.EventGridLocalAuthenticationPosture localAuthentication,
        EventGridEvidenceCompletenessPackageContext package)
    {
        ArgumentNullException.ThrowIfNull(package);

        string normalizedId = ArmResourceIdNormalizer.Normalize(resourceId);
        IReadOnlyList<AzureInventoryEventGridSubscriptionRow> scoped = ScopeSubscriptions(package.Subscriptions, normalizedId);

        bool publisherEnumerationDenied = package.PackagePublisherEnumerationDenied
            || (!package.EventGridSubscriptionsFilePresent
                && localAuthentication != AzureInventorySecurityBaselineClassifier.EventGridLocalAuthenticationPosture.InsufficientEvidence);

        string? subscriptionCollectionStatus = ResolveSubscriptionCollectionStatus(
            publisherEnumerationDenied,
            package.EventGridSubscriptionsFilePresent,
            scoped);

        bool destinationAuthenticationUnverified = scoped.Any(RowDestinationAuthenticationUnverified);

        return new(
            localAuthentication,
            subscriptionCollectionStatus,
            destinationAuthenticationUnverified,
            publisherEnumerationDenied);
    }

    private static IReadOnlyList<AzureInventoryEventGridSubscriptionRow> ScopeSubscriptions(
        IReadOnlyList<AzureInventoryEventGridSubscriptionRow> subscriptions,
        string normalizedPublisherId)
    {
        List<AzureInventoryEventGridSubscriptionRow> scoped = [];

        foreach (AzureInventoryEventGridSubscriptionRow row in subscriptions)
        {
            if (string.Equals(
                    ArmResourceIdNormalizer.Normalize(row.SourceResourceId),
                    normalizedPublisherId,
                    StringComparison.OrdinalIgnoreCase))
                scoped.Add(row);
        }

        return scoped;
    }

    private static string? ResolveSubscriptionCollectionStatus(
        bool publisherEnumerationDenied,
        bool subscriptionsFilePresent,
        IReadOnlyList<AzureInventoryEventGridSubscriptionRow> scopedSubscriptions)
    {
        if (publisherEnumerationDenied)
            return null;

        if (!subscriptionsFilePresent)
            return null;

        AzureInventoryEventGridSubscriptionRow? incomplete = scopedSubscriptions.FirstOrDefault(static row =>
            !row.CollectionStatus.Equals(
                AzureInventoryAdfLinkedServiceCollectionStatus.Succeeded,
                StringComparison.OrdinalIgnoreCase));

        if (incomplete is not null)
            return incomplete.CollectionStatus;

        return AzureInventoryAdfLinkedServiceCollectionStatus.Succeeded;
    }

    private static bool RowDestinationAuthenticationUnverified(AzureInventoryEventGridSubscriptionRow row)
    {
        if (!row.CollectionStatus.Equals(
                AzureInventoryAdfLinkedServiceCollectionStatus.Succeeded,
                StringComparison.OrdinalIgnoreCase))
            return false;

        string authentication = AzureInventoryEventGridDeliveryAuthentication.Normalize(row.DeliveryAuthentication);

        return authentication is AzureInventoryEventGridDeliveryAuthentication.Unknown
            or AzureInventoryEventGridDeliveryAuthentication.DirectUnverified;
    }
}