import type { DeferredChunkManifestEntry } from "@/lib/operator/deferred-chunk-manifest";

/** TB-2371 — alerts inbox deferred chunk catalog. */
export const ALERTS_INBOX_CHUNK_MANIFEST: readonly DeferredChunkManifestEntry[] = [
  {
    id: "alerts-inbox-interactive-client",
    label: "Loading alerts inbox",
    variant: "section",
    modulePath: "@/components/alerts/AlertsInboxInteractiveClient",
    exportName: "AlertsInboxInteractiveClient",
  },
  {
    id: "alerts-inbox-governance-context-panel",
    label: "Loading alerts context",
    variant: "context",
    modulePath: "@/components/alerts/AlertsGovernanceContextPanel",
    exportName: "AlertsGovernanceContextPanel",
  },
  {
    id: "alerts-inbox-dialogs",
    label: "Loading alert dialogs",
    variant: "panel",
    modulePath: "@/components/alerts/AlertsInboxDialogs",
    exportName: "AlertsInboxDialogs",
  },
  {
    id: "alerts-hub-buyer-chrome",
    label: "Loading alerts buyer chrome",
    variant: "panel",
    modulePath: "@/app/(operator)/governance/alerts/AlertsHubBuyerChrome",
    exportName: "AlertsHubBuyerChrome",
  },
] as const;
