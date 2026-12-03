using System.Text.Json;

using ArchLucid.Core.InfraEvidence;

using Azure.Core;

namespace ArchLucid.Core.AzureExtractor;

/// <summary>
///     Parses VNet peering ARM ids and nested <c>virtualNetworkPeerings</c> JSON for inventory edges.
/// </summary>
public static class AzureInventoryVnetPeeringParser
{
    public const string PeeringsPropertyKey = "virtualNetworkPeerings";

    public const string RemoteVirtualNetworkIdPropertyKey = "remoteVirtualNetwork.id";

    private const string PeeringArmSegment = "/virtualNetworkPeerings";

    public static bool IsVirtualNetworkResourceType(string? resourceType)
    {
        if (string.IsNullOrWhiteSpace(resourceType))
        {
            return false;
        }

        return resourceType.EndsWith("/virtualNetworks", StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsPeeringResourceType(string? resourceType)
    {
        if (string.IsNullOrWhiteSpace(resourceType))
        {
            return false;
        }

        return resourceType.EndsWith("/virtualNetworkPeerings", StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsPeeringResourceId(string? azureResourceId)
    {
        if (string.IsNullOrWhiteSpace(azureResourceId))
        {
            return false;
        }

        return azureResourceId.Contains(PeeringArmSegment, StringComparison.OrdinalIgnoreCase);
    }

    public static string? TryGetParentVirtualNetworkArmId(string? peeringArmId)
    {
        if (string.IsNullOrWhiteSpace(peeringArmId))
        {
            return null;
        }

        int markerIndex = peeringArmId.IndexOf(PeeringArmSegment, StringComparison.OrdinalIgnoreCase);

        if (markerIndex <= 0)
        {
            return null;
        }

        string parentId = peeringArmId[..markerIndex];

        return string.IsNullOrWhiteSpace(parentId) ? null : parentId;
    }

    public static bool HasRemoteVnetIds(string? peeringsJson)
    {
        return EnumerateRemoteVnetIds(peeringsJson).Count > 0;
    }

    public static IReadOnlyList<string> EnumerateRemoteVnetIds(string? peeringsJson)
    {
        return ParsePeerings(peeringsJson)
            .Where(record => !string.IsNullOrWhiteSpace(record.RemoteVirtualNetworkArmId))
            .Select(record => record.RemoteVirtualNetworkArmId!)
            .ToList();
    }

    /// <summary>
    ///     Remote VNet ARM ids for peerings whose stored state is <c>Connected</c> only.
    /// </summary>
    public static IReadOnlyList<string> EnumerateConnectedRemoteVnetArmIds(string? peeringsJson)
    {
        return ParsePeerings(peeringsJson)
            .Where(record =>
                !string.IsNullOrWhiteSpace(record.RemoteVirtualNetworkArmId)
                && IsConnectedPeeringState(record.PeeringState))
            .Select(record => record.RemoteVirtualNetworkArmId!)
            .ToList();
    }

    public static string? TryReadPeeringStateFromProperties(IReadOnlyDictionary<string, string?>? properties)
    {
        if (properties is null)
        {
            return null;
        }

        foreach (KeyValuePair<string, string?> pair in properties)
        {
            if (!string.Equals(pair.Key, "peeringState", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            return string.IsNullOrWhiteSpace(pair.Value) ? null : pair.Value.Trim();
        }

        return null;
    }

    public static IReadOnlyList<AzureInventoryVnetPeeringRecord> ParsePeerings(string? peeringsJson)
    {
        if (string.IsNullOrWhiteSpace(peeringsJson))
        {
            return [];
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(peeringsJson);
            JsonElement peeringsRoot = document.RootElement;

            if (peeringsRoot.ValueKind is JsonValueKind.String)
            {
                string? nestedPeeringsJson = peeringsRoot.GetString();

                if (string.IsNullOrWhiteSpace(nestedPeeringsJson))
                {
                    return [];
                }

                return ParsePeerings(nestedPeeringsJson);
            }

            if (peeringsRoot.ValueKind is not JsonValueKind.Array)
            {
                return [];
            }

            List<AzureInventoryVnetPeeringRecord> peerings = [];

            foreach (JsonElement peering in peeringsRoot.EnumerateArray())
            {
                string? remoteVnetId = TryReadRemoteVnetId(peering);

                if (string.IsNullOrWhiteSpace(remoteVnetId))
                {
                    continue;
                }

                peerings.Add(new AzureInventoryVnetPeeringRecord
                {
                    RemoteVirtualNetworkArmId = remoteVnetId,
                    PeeringState = TryReadPeeringState(peering),
                });
            }

            return peerings;
        }
        catch (JsonException)
        {
            return [];
        }
    }

    public static bool IsConnectedPeeringState(string? peeringState)
    {
        return string.Equals(peeringState, "Connected", StringComparison.OrdinalIgnoreCase);
    }

    private static string? TryReadPeeringState(JsonElement peering)
    {
        if (!AzureExtractorJsonObjectElement.TryUnwrapObject(peering, out JsonElement peeringObject))
        {
            if (peering.ValueKind is not JsonValueKind.Object)
            {
                return null;
            }

            peeringObject = peering;
        }

        if (peeringObject.TryGetProperty("properties", out JsonElement properties)
            && properties.ValueKind is JsonValueKind.Object
            && properties.TryGetProperty("peeringState", out JsonElement stateElement)
            && stateElement.ValueKind is JsonValueKind.String)
        {
            return stateElement.GetString();
        }

        if (peeringObject.TryGetProperty("peeringState", out JsonElement directState)
            && directState.ValueKind is JsonValueKind.String)
        {
            return directState.GetString();
        }

        return null;
    }

    public static string? TryReadRemoteVnetId(JsonElement peering)
    {
        if (!AzureExtractorJsonObjectElement.TryUnwrapObject(peering, out JsonElement peeringObject))
        {
            if (peering.ValueKind is JsonValueKind.String)
            {
                return NormalizeArmId(peering.GetString());
            }

            if (peering.ValueKind is not JsonValueKind.Object)
            {
                return null;
            }

            peeringObject = peering;
        }

        if (peeringObject.TryGetProperty("properties", out JsonElement properties)
            && properties.ValueKind is JsonValueKind.Object)
        {
            string? nested = TryReadRemoteVnetIdFromObject(properties);

            if (!string.IsNullOrWhiteSpace(nested))
            {
                return nested;
            }
        }

        return TryReadRemoteVnetIdFromObject(peeringObject);
    }

    public static bool HasPeeringCollectionEvidence(
        string? resourceType,
        string? azureResourceId,
        IReadOnlyDictionary<string, string>? properties)
    {
        if (IsPeeringResourceType(resourceType) || IsPeeringResourceId(azureResourceId))
        {
            return true;
        }

        if (!TryGetPeeringsJson(properties, out string? peeringsJson))
        {
            return false;
        }

        return HasRemoteVnetIds(peeringsJson);
    }

    public static bool TryGetPeeringsJson(
        IReadOnlyDictionary<string, string>? properties,
        out string? peeringsJson)
    {
        peeringsJson = null;

        if (properties is null)
        {
            return false;
        }

        // Inventory property bags are not guaranteed to use a case-insensitive comparer.

        foreach (KeyValuePair<string, string> pair in properties)
        {
            if (!string.Equals(pair.Key, PeeringsPropertyKey, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (string.IsNullOrWhiteSpace(pair.Value))
            {
                return false;
            }

            peeringsJson = pair.Value;
            return true;
        }

        return false;
    }

    public static string? TryReadRemoteVnetIdFromProperties(IReadOnlyDictionary<string, string?>? properties)
    {
        if (properties is null)
        {
            return null;
        }

        if (properties.TryGetValue(RemoteVirtualNetworkIdPropertyKey, out string? dotted)
            && !string.IsNullOrWhiteSpace(dotted))
        {
            return NormalizeArmId(dotted);
        }

        if (properties.TryGetValue("remoteVirtualNetwork", out string? blob)
            && !string.IsNullOrWhiteSpace(blob))
        {
            string? fromBlob = TryReadRemoteVnetIdFromJsonBlob(blob);

            if (!string.IsNullOrWhiteSpace(fromBlob))
            {
                return fromBlob;
            }
        }

        return null;
    }

    private static string? TryReadRemoteVnetIdFromJsonBlob(string blob)
    {
        string trimmed = blob.Trim();

        if (trimmed.StartsWith('/'))
        {
            return NormalizeArmId(trimmed);
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(trimmed);

            JsonElement root = document.RootElement;
            string? wrappedId = TryReadRemoteVnetId(root);

            if (wrappedId is not null || root.ValueKind is not JsonValueKind.Object)
            {
                return wrappedId;
            }

            // Some snapshots store the reference itself rather than the surrounding peering object.
            string? directId = AzureInventoryNetworkInterfaceIpConfigurationReferenceReader.TryReadArmId(root);
            return directId is not null
                && ResourceIdentifier.TryParse(directId, out ResourceIdentifier? identifier)
                && identifier is not null
                && string.Equals(identifier.ResourceType.ToString(), "Microsoft.Network/virtualNetworks", StringComparison.OrdinalIgnoreCase)
                ? directId
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? TryReadRemoteVnetIdFromObject(JsonElement element)
    {
        if (!element.TryGetProperty("remoteVirtualNetwork", out JsonElement remote))
        {
            return null;
        }

        string? armId = AzureInventoryNetworkInterfaceIpConfigurationReferenceReader.TryReadArmId(remote);

        if (string.IsNullOrWhiteSpace(armId))
        {
            return null;
        }

        return NormalizeArmId(armId);
    }

    private static string? NormalizeArmId(string? azureResourceId)
    {
        if (string.IsNullOrWhiteSpace(azureResourceId))
        {
            return null;
        }

        string working = PercentDecodeBounded.Decode(azureResourceId.Trim());

        string normalized = ArmResourceIdNormalizer.Normalize(working);

        return string.IsNullOrWhiteSpace(normalized) ? null : normalized;
    }
}
