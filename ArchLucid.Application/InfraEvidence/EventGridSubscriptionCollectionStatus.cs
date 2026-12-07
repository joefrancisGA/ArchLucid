namespace ArchLucid.Application.InfraEvidence;

/// <summary>
/// Collection outcomes for Event Grid subscription rows. Values match the shared inventory vocabulary
/// without tying Event Grid completeness to the ADF linked-service type name.
/// </summary>
internal static class EventGridSubscriptionCollectionStatus
{
    internal const string Succeeded = "Succeeded";

    internal static bool IsSucceeded(string? status) =>
        string.Equals(status, Succeeded, StringComparison.OrdinalIgnoreCase);
}
