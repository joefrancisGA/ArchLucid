namespace ArchLucid.Core.Notifications.Teams;

/// <summary>
///     Hostname suffix rules aligned with <c>archlucid-ui/src/lib/integration-webhook-hostname.ts</c>.
/// </summary>
public static class TeamsWebhookHostname
{
    public static bool IsTeamsWebhookHostname(string hostname)
    {
        if (HostnameEndsWithLabels(hostname, ["outlook", "office", "com"]))
        {
            return true;
        }

        return HostnameEndsWithLabels(hostname, ["webhook", "office", "com"]);
    }

    private static bool HostnameEndsWithLabels(string hostname, string[] suffixLabels)
    {
        string[] labels = hostname.ToLowerInvariant()
            .Split('.', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (labels.Length < suffixLabels.Length)
        {
            return false;
        }

        int offset = labels.Length - suffixLabels.Length;

        for (int index = 0; index < suffixLabels.Length; index++)
        {
            if (!string.Equals(labels[offset + index], suffixLabels[index], StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }
}