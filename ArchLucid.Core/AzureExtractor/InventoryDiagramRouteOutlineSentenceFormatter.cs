namespace ArchLucid.Core.AzureExtractor;

/// <summary>Outline-only route sentences for workloads (NR-23).</summary>
public static class InventoryDiagramRouteOutlineSentenceFormatter
{
    public static string? TryFormat(AzureInventoryRouteTableRoute route, string? resolvedNextHopName)
    {
        ArgumentNullException.ThrowIfNull(route);

        string? addressPrefix = route.AddressPrefix?.Trim();
        string nextHopType = route.NextHopType?.Trim() ?? string.Empty;

        if (nextHopType.Equals("Internet", StringComparison.OrdinalIgnoreCase))
        {
            if (string.IsNullOrEmpty(addressPrefix))
            {
                return "Address prefix was not stored. Next hop type is Internet. This is not observed traffic.";
            }

            return $"Route to {addressPrefix} uses next hop type Internet. This is not observed traffic.";
        }

        if (nextHopType.Equals("None", StringComparison.OrdinalIgnoreCase))
        {
            return string.IsNullOrEmpty(addressPrefix)
                ? "Address prefix was not stored. Next hop type None was stored (no next-hop resource). This is not observed traffic."
                : $"Route to {addressPrefix} uses next hop type None. This is not observed traffic.";
        }

        if (nextHopType.Equals("VnetLocal", StringComparison.OrdinalIgnoreCase))
        {
            return string.IsNullOrEmpty(addressPrefix)
                ? "Address prefix was not stored. Next hop type is VnetLocal. This is not observed traffic."
                : $"Route to {addressPrefix} uses next hop type VnetLocal. This is not observed traffic.";
        }

        if (string.Equals(addressPrefix, "0.0.0.0/0", StringComparison.Ordinal))
        {
            return string.IsNullOrWhiteSpace(nextHopType)
                ? "Default route 0.0.0.0/0 was not drawn. Next hop type was not stored. This is not observed traffic."
                : $"Default route 0.0.0.0/0 was not drawn. Next hop type is {nextHopType}. This is not observed traffic.";
        }

        if (string.IsNullOrWhiteSpace(resolvedNextHopName))
        {
            if (string.IsNullOrWhiteSpace(route.NextHopType))
            {
                return "Next hop type was not stored";
            }

            if (RequiresResolvableNextHop(route))
            {
                string hopTypeLabel = string.IsNullOrWhiteSpace(nextHopType)
                    ? "Next hop type was not stored"
                    : nextHopType;

                return string.IsNullOrEmpty(addressPrefix)
                    ? $"Address prefix was not stored. Next hop name was not stored for {hopTypeLabel}."
                    : $"Next hop name was not stored for {hopTypeLabel} on {addressPrefix}.";
            }

            return null;
        }

        return string.IsNullOrEmpty(addressPrefix)
            ? $"Address prefix was not stored. The route names {resolvedNextHopName} as the next hop. This is not observed traffic."
            : $"Route to {addressPrefix} names {resolvedNextHopName} as the next hop. This is not observed traffic.";
    }

    private static bool RequiresResolvableNextHop(AzureInventoryRouteTableRoute route)
    {
        string nextHopType = route.NextHopType?.Trim() ?? string.Empty;

        if (nextHopType.Equals("Internet", StringComparison.OrdinalIgnoreCase)
            || nextHopType.Equals("VnetLocal", StringComparison.OrdinalIgnoreCase)
            || nextHopType.Equals("None", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return true;
    }
}
