using System.Text.Json;

using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Integrations.AzureExtractor;

public sealed partial class GetOnlyHostedAzureArmReadClient
{
    private const string PolicyExemptionsApiVersion = "2022-07-01-preview";
    private const string PolicyEnrollmentsApiVersion = "2026-01-01-preview";

    public async Task<HostedAzurePolicyLinkCapture> ListSubscriptionPolicyLinksAsync(
        string accessToken, string subscriptionId, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(accessToken);
        HostedAzureExtractorGuidValidator.RequireAzureGuid(nameof(subscriptionId), subscriptionId);
        string scope = $"/subscriptions/{Guid.Parse(subscriptionId):D}";

        HostedAzurePolicyLinkList exemptions = await ListPolicyLinksAsync(accessToken, scope,
            "policyExemptions", PolicyExemptionsApiVersion, cancellationToken).ConfigureAwait(false);
        HostedAzurePolicyLinkList enrollments = await ListPolicyLinksAsync(accessToken, scope,
            "policyEnrollments", PolicyEnrollmentsApiVersion, cancellationToken).ConfigureAwait(false);

        return new(scope, exemptions, enrollments);
    }

    private async Task<HostedAzurePolicyLinkList> ListPolicyLinksAsync(string accessToken, string scope,
        string collection, string apiVersion, CancellationToken cancellationToken)
    {
        string path = $"{scope}/providers/Microsoft.Authorization/{collection}";
        // Do not filter out descendant entries or expired exemptions. The existing evaluator
        // determines applicability to each resource/member and evaluates expiry at assessment time.
        Dictionary<string, JsonElement> rows = new(StringComparer.OrdinalIgnoreCase);
        bool invalidRows = false;
        bool incomplete;
        try
        {
            ArmPaginationResult result = await ReadArmObjectPagesAsync(
                accessToken, $"https://management.azure.com{path}?api-version={apiVersion}",
                next => HostedAzureArmNextLinkValidator.EnsureTargetsExactArmRelativeListingPath(next, path),
                item =>
                {
                    if (!TryProjectPolicyLink(item, scope, collection, out string id, out JsonElement row))
                        invalidRows = true;
                    else if (!rows.TryAdd(id, row) && !JsonElement.DeepEquals(rows[id], row))
                        invalidRows = true;
                },
                cancellationToken).ConfigureAwait(false);
            incomplete = result.PartialCollection || invalidRows;
        }
        catch (InvalidOperationException)
        {
            // The shared enumerator throws on untrusted/wrong-scope nextLink. Never send
            // such a request and never elevate the received prefix to complete evidence.
            incomplete = true;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            incomplete = true;
        }
        catch (TimeoutException)
        {
            incomplete = true;
        }

        cancellationToken.ThrowIfCancellationRequested();
        string status = !incomplete ? "complete" : rows.Count == 0 ? "unavailable" : "partial";
        return new(status, TimeProvider.System.GetUtcNow(), rows.Values.ToArray());
    }

    private static bool TryProjectPolicyLink(JsonElement row, string scope, string collection,
        out string id, out JsonElement projected)
    {
        id = ReadPolicyLinkString(row, "id") ?? string.Empty;
        projected = default;
        if (!IsRelatedPolicyLinkId(id, scope, collection)
            || !row.TryGetProperty("properties", out JsonElement props) || props.ValueKind != JsonValueKind.Object
            || ReadPolicyLinkString(props, "policyAssignmentId") is not { } assignment
            || !IsRelatedPolicyLinkId(assignment, scope, "policyAssignments"))
            return false;

        // Free-text descriptions, arbitrary metadata and other raw ARM properties are
        // not inputs to baseline assessment and do not belong in this companion.
        Dictionary<string, object> evidence = new(StringComparer.Ordinal) { ["policyAssignmentId"] = assignment };
        foreach (string name in new[] { "policyDefinitionReferenceIds", "resourceSelectors" })
        {
            if (!props.TryGetProperty(name, out JsonElement value) || value.ValueKind == JsonValueKind.Null)
                continue;

            if (value.ValueKind != JsonValueKind.Array
                || (name == "policyDefinitionReferenceIds" && value.EnumerateArray().Any(static item =>
                    item.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(item.GetString())))
                || (name == "resourceSelectors" && value.EnumerateArray().Any(static item =>
                    item.ValueKind != JsonValueKind.Object)))
                return false;

            evidence[name] = value;
        }

        if (string.Equals(collection, "policyExemptions", StringComparison.Ordinal)
            && props.TryGetProperty("expiresOn", out JsonElement expiry) && expiry.ValueKind != JsonValueKind.Null)
        {
            if (expiry.ValueKind != JsonValueKind.String || !expiry.TryGetDateTimeOffset(out _))
                return false;
            evidence["expiresOn"] = expiry;
        }

        projected = JsonSerializer.SerializeToElement(new { id, properties = evidence });
        return true;
    }

    private static string? ReadPolicyLinkString(JsonElement row, string property) =>
        row.TryGetProperty(property, out JsonElement value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static bool IsRelatedPolicyLinkId(string id, string subscriptionScope, string collection)
    {
        if (string.IsNullOrWhiteSpace(id) || !id.StartsWith('/') || id.IndexOfAny(['?', '#', '\\']) >= 0)
            return false;
        string segment = $"/providers/Microsoft.Authorization/{collection}/";
        int index = id.LastIndexOf(segment, StringComparison.OrdinalIgnoreCase);
        if (index < 0 || index + segment.Length == id.Length || id.IndexOf('/', index + segment.Length) >= 0)
            return false;
        if (index == 0)
            return true;

        string scope = id[..index];
        const string managementGroupPrefix = "/providers/Microsoft.Management/managementGroups/";
        return string.Equals(scope, subscriptionScope, StringComparison.OrdinalIgnoreCase)
            || ArmResourceIdNormalizer.IsDescendantOf(scope, subscriptionScope)
            || (scope.StartsWith(managementGroupPrefix, StringComparison.OrdinalIgnoreCase)
                && scope.Length > managementGroupPrefix.Length && scope.IndexOf('/', managementGroupPrefix.Length) < 0);
    }
}
