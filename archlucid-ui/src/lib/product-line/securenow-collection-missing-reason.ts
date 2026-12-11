import { SECURENOW_LIVE_AZURE_INVENTORY_OPTIONAL_SENTENCE } from "@/lib/product-line/securenow-live-azure-inventory-optional-copy";

export type SecureNowCollectionMissingInput = {
  readonly hasConfiguredProvider: boolean;
  readonly azureSubscriptionIdsPresent: boolean;
  readonly hasSuccessfulPull: boolean;
};

export const SECURENOW_COLLECTION_MISSING_STATUS_LINE = "Collection status: Missing." as const;

export const SECURENOW_COLLECTION_READER_ROLE_LINE =
  "Connector role: Reader on the subscription in scope." as const;

export function formatSecureNowHomeSubscriptionScopeLine(subscriptionLabel: string | null | undefined): string {
  const trimmed = subscriptionLabel?.trim() ?? "";

  if (trimmed.length === 0) {
    return "Subscription scope: not selected.";
  }

  return `Subscription scope: ${trimmed}.`;
}

/** One buyer-safe reason when SecureNow has no current capture. */
export function resolveSecureNowCollectionMissingDetail(
  input: SecureNowCollectionMissingInput,
): string {
  const optional = SECURENOW_LIVE_AZURE_INVENTORY_OPTIONAL_SENTENCE;

  if (!input.hasConfiguredProvider) {
    return `No Azure cloud connection is configured. ${optional} Next: grant Reader role on one Azure subscription in Azure connections.`;
  }

  if (!input.azureSubscriptionIdsPresent) {
    return `Azure subscription scope is not selected on your Azure cloud connection. ${optional} Next: select one Azure subscription for the SecureNow scope.`;
  }

  if (!input.hasSuccessfulPull) {
    return `Azure inventory capture failed or has not finished. ${optional} Next: upload an extractor ZIP on Manual upload, or run your scheduled extractor.`;
  }

  return "Azure inventory collection status is missing for this scope.";
}

export function shouldShowSecureNowCollectionMissingBlock(
  input: SecureNowCollectionMissingInput,
): boolean {
  return !input.hasSuccessfulPull;
}

/** Buyer-safe subscription label for the collection-missing block (Azure connection scope). */
export function resolveSecureNowCloudConnectionsSubscriptionScopeLabel(input: {
  readonly azureSubscriptionIdsPresent: boolean;
  readonly azureSubscriptionSummary: string | null | undefined;
}): string | null {
  if (!input.azureSubscriptionIdsPresent) {
    return null;
  }

  const trimmed = input.azureSubscriptionSummary?.trim() ?? "";

  if (trimmed.length === 0 || trimmed === "Connection not recorded") {
    return null;
  }

  return trimmed;
}
