using static ArchLucid.Application.Alerts.GovernedMaintenanceShadowJournal;
using static ArchLucid.Application.Alerts.GovernedMaintenanceShadowPolicy;

namespace ArchLucid.Application.Alerts;

/// <summary>Offline classifier for whether a coalescing preview remains bound to stored shadow custody.</summary>
internal static class GovernedMaintenanceShadowTicketBinding
{
    internal sealed record Classification(bool CoalescingPreviewAuthorized, string Reason);

    internal static Classification Classify(string effectivePolicyPin, Ticket? storedTicket, Disposition preview)
    {
        if (preview != Disposition.WouldCoalesce)
            return new(false, "preview-not-coalescing");

        if (!TryCanonicalPin(effectivePolicyPin, out string effective))
            return new(false, "effective-policy-pin-invalid");

        if (storedTicket is null)
            return new(true, "no-prior-ticket");

        if (!TryCanonicalPin(storedTicket.PolicyPin, out string stored))
            return new(false, "stored-policy-pin-invalid");

        if (string.Equals(effective, stored, StringComparison.Ordinal))
            return new(true, "stored-policy-pin-matches");

        return new(false, "stored-policy-pin-drift");
    }

    private static bool TryCanonicalPin(string? pin, out string canonical)
    {
        canonical = string.Empty;

        if (string.IsNullOrWhiteSpace(pin))
            return false;

        string trimmed = pin.Trim();

        if (trimmed.Length != 71 || !trimmed.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase))
            return false;

        string hex = trimmed[7..];

        foreach (char character in hex)
        {
            if (!char.IsAsciiHexDigit(character))
                return false;
        }

        canonical = "sha256:" + hex.ToLowerInvariant();
        return true;
    }

    internal static bool TreatCoalescingPreviewAsAuthorized(string effectivePolicyPin, Ticket? storedTicket, Disposition preview) =>
        Classify(effectivePolicyPin, storedTicket, preview).CoalescingPreviewAuthorized;
}