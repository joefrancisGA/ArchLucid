import { listAlertsCursor } from "@/lib/api";
import type { ApiLoadFailureState } from "@/lib/api-load-failure";
import { toApiLoadFailure } from "@/lib/api-load-failure";
import { isBuyerPolishedOperatorShellEnv } from "@/lib/demo-ui-env";
import { shouldMergeOperatorDemoAlertSample, tryStaticDemoAlertInboxRow } from "@/lib/operator/operator-static-demo";
import type { AlertRecord } from "@/types/alerts";

import type { AlertsInboxPageModel, AlertsInboxSearchParams } from "./alerts-inbox-page-model";

export const ALERTS_INBOX_PAGE_SIZE = 25;

/** Radix Select maps this to null API filter for “all statuses”. */
export const ALERTS_INBOX_ALL_STATUSES_VALUE = "__all__";

/** An example may fill an empty initial view, but it is not part of the cursor stream. */
export function shouldUseAlertsInboxDemoSample(
  statusFilter: string | null,
  cursor: string | null,
  page?: Pick<AlertsInboxPageModel, "items" | "nextCursor" | "hasMore">,
): boolean {
  return (cursor ?? "").trim().length === 0
    && (statusFilter === null || statusFilter === "Open")
    && (page === undefined || (page.items.length === 0 && !page.hasMore && page.nextCursor === null))
    && shouldMergeOperatorDemoAlertSample();
}

/** Server loader for the alerts inbox first paint (TB-564) — keyset/cursor page. */
export async function loadAlertsInboxPageModel(
  resolved: AlertsInboxSearchParams = {},
): Promise<AlertsInboxPageModel> {
  const status = (resolved.status ?? "Open").trim().length > 0 ? (resolved.status ?? "Open") : "Open";
  const cursor = (resolved.cursor ?? "").trim();
  const pageSize = ALERTS_INBOX_PAGE_SIZE;
  const buyerPolishedShell = isBuyerPolishedOperatorShellEnv();

  let items: AlertRecord[] = [];
  let nextCursor: string | null = null;
  let hasMore = false;
  let loadFailure: ApiLoadFailureState | null = null;
  let usedDemoSample = false;

  const statusFilter = status === ALERTS_INBOX_ALL_STATUSES_VALUE ? null : status;

  try {
    const data = await listAlertsCursor(statusFilter, pageSize, cursor);

    items = data.items;
    nextCursor = data.nextCursor;
    hasMore = data.hasMore;
  } catch (error: unknown) {
    loadFailure = toApiLoadFailure(error);
  }

  if (shouldUseAlertsInboxDemoSample(statusFilter, cursor, { items, nextCursor, hasMore })) {
    items = [tryStaticDemoAlertInboxRow()];
    usedDemoSample = true;
    loadFailure = null;
  }

  return {
    status,
    page: 1,
    pageSize,
    cursor,
    items,
    nextCursor,
    hasMore,
    loadFailure,
    buyerPolishedShell,
    usedDemoSample,
  };
}
