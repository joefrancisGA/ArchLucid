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

        if (storedTicket is null)
            return new(true, "no-prior-ticket");

        if (string.Equals(effectivePolicyPin, storedTicket.PolicyPin, StringComparison.Ordinal))
            return new(true, "stored-policy-pin-matches");

        return new(false, "stored-policy-pin-drift");
    }

    internal static bool TreatCoalescingPreviewAsAuthorized(string effectivePolicyPin, Ticket? storedTicket, Disposition preview) =>
        Classify(effectivePolicyPin, storedTicket, preview).CoalescingPreviewAuthorized;
}