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
  {
    id: "alerts-inbox-vocabulary-rails",
    label: "Loading alerts vocabulary rails",
    variant: "compact",
    modulePath: "@/components/alerts/AlertsInboxVocabularyRails",
    exportName: "AlertsInboxVocabularyRails",
  },
  {
    id: "alerts-inbox-next-review-footer",
    label: "Loading next-review footer",
    variant: "compact",
    modulePath: "@/components/alerts/AlertsInboxNextReviewFooterClient",
    exportName: "AlertsInboxNextReviewFooterClient",
  },
] as const;
