using System.Text.Json;

namespace ArchLucid.Integrations.AzureExtractor;

/// <summary>Evidence and coverage observed for one scoped Azure Policy ARM list.</summary>
public sealed record HostedAzurePolicyLinkList(
    string Status, DateTimeOffset ObservedAtUtc, IReadOnlyList<JsonElement> Rows);
