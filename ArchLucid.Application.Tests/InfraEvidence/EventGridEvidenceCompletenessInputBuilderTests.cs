using ArchLucid.Application.InfraEvidence;
using ArchLucid.ArtifactSynthesis.Classifiers;
using ArchLucid.Core.AzureExtractor;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
public sealed class EventGridEvidenceCompletenessInputBuilderTests
{
    private const string Topic =
        "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.EventGrid/topics/topic1";

    [Fact]
    public void Missing_subscription_file_marks_publisher_enumeration_denied_when_local_auth_is_observed()
    {
        EventGridEvidenceCompletenessPackageContext package = new(false, [], false);

        EventGridEvidenceCompletenessInput input = EventGridEvidenceCompletenessInputBuilder.BuildForPublisher(
            Topic,
            AzureInventorySecurityBaselineClassifier.EventGridLocalAuthenticationPosture.Disabled,
            package);

        Assert.True(input.PublisherEnumerationDenied);
        Assert.Null(input.SubscriptionCollectionStatus);
    }

    [Fact]
    public void Failed_subscription_row_prevents_succeeded_collection_status()
    {
        AzureInventoryEventGridSubscriptionRow row = new()
        {
            SourceResourceId = Topic,
            SubscriptionName = "sub1",
            CollectionStatus = AzureInventoryAdfLinkedServiceCollectionStatus.Forbidden,
        };
        EventGridEvidenceCompletenessPackageContext package = new(true, [row], false);

        EventGridEvidenceCompletenessInput input = EventGridEvidenceCompletenessInputBuilder.BuildForPublisher(
            Topic,
            AzureInventorySecurityBaselineClassifier.EventGridLocalAuthenticationPosture.Disabled,
            package);

        Assert.False(input.PublisherEnumerationDenied);
        Assert.Equal(AzureInventoryAdfLinkedServiceCollectionStatus.Forbidden, input.SubscriptionCollectionStatus);
    }

    [Fact]
    public void Non_succeeded_subscription_status_is_preserved_instead_of_rewritten_as_forbidden()
    {
        AzureInventoryEventGridSubscriptionRow succeeded = new()
        {
            SourceResourceId = Topic,
            SubscriptionName = "sub-ok",
            CollectionStatus = AzureInventoryAdfLinkedServiceCollectionStatus.Succeeded,
        };
        AzureInventoryEventGridSubscriptionRow missing = new()
        {
            SourceResourceId = Topic,
            SubscriptionName = "sub-missing",
            CollectionStatus = AzureInventoryAdfLinkedServiceCollectionStatus.NotFound,
        };
        EventGridEvidenceCompletenessPackageContext package = new(true, [succeeded, missing], false);

        EventGridEvidenceCompletenessInput input = EventGridEvidenceCompletenessInputBuilder.BuildForPublisher(
            Topic,
            AzureInventorySecurityBaselineClassifier.EventGridLocalAuthenticationPosture.Disabled,
            package);

        Assert.Equal(AzureInventoryAdfLinkedServiceCollectionStatus.NotFound, input.SubscriptionCollectionStatus);
    }

    [Fact]
    public void Unknown_delivery_authentication_surfaces_destination_uncertainty()
    {
        AzureInventoryEventGridSubscriptionRow row = new()
        {
            SourceResourceId = Topic,
            SubscriptionName = "sub1",
            CollectionStatus = AzureInventoryAdfLinkedServiceCollectionStatus.Succeeded,
            DeliveryAuthentication = AzureInventoryEventGridDeliveryAuthentication.Unknown,
        };
        EventGridEvidenceCompletenessPackageContext package = new(true, [row], false);

        EventGridEvidenceCompletenessInput input = EventGridEvidenceCompletenessInputBuilder.BuildForPublisher(
            Topic,
            AzureInventorySecurityBaselineClassifier.EventGridLocalAuthenticationPosture.Disabled,
            package);

        Assert.True(input.DestinationAuthenticationUnverified);
        Assert.Equal(AzureInventoryAdfLinkedServiceCollectionStatus.Succeeded, input.SubscriptionCollectionStatus);
    }

    [Fact]
    public void Manifest_partial_child_enumeration_denies_publisher_enumeration()
    {
        EventGridEvidenceCompletenessPackageContext package = new(true, [], true);

        EventGridEvidenceCompletenessInput input = EventGridEvidenceCompletenessInputBuilder.BuildForPublisher(
            Topic,
            AzureInventorySecurityBaselineClassifier.EventGridLocalAuthenticationPosture.Disabled,
            package);

        Assert.True(input.PublisherEnumerationDenied);
    }
}