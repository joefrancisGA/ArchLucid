using ArchLucid.Core.AzureExtractor;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>Companion Event Grid signals from a scoped Azure extractor ZIP.</summary>
public sealed class EventGridEvidenceCompletenessPackageContext(
    bool eventGridSubscriptionsFilePresent,
    IReadOnlyList<AzureInventoryEventGridSubscriptionRow> subscriptions,
    bool packagePublisherEnumerationDenied)
{
    public bool EventGridSubscriptionsFilePresent { get; } = eventGridSubscriptionsFilePresent;

    public IReadOnlyList<AzureInventoryEventGridSubscriptionRow> Subscriptions { get; } =
        subscriptions ?? throw new ArgumentNullException(nameof(subscriptions));

    public bool PackagePublisherEnumerationDenied { get; } = packagePublisherEnumerationDenied;

    public static EventGridEvidenceCompletenessPackageContext Empty { get; } =
        new(false, [], false);
}