import {
  fetchAlertsInboxWorkspaceContext as fetchAlertsInboxWorkspaceContextApi,
  getAlertsInboxSummary,
  listAlertsCursor,
} from "@/lib/api";
import type { ApiLoadFailureState } from "@/lib/api-load-failure";
import { toApiLoadFailure } from "@/lib/api-load-failure";
import type { AlertsInboxSummaryCounts } from "@/lib/alerts-inbox-summary";
import type { AlertsInboxWorkspaceContext } from "@/lib/alerts-inbox-workspace-context";
import { tryStaticDemoAlertInboxRow } from "@/lib/operator/operator-static-demo";
import {
  ALERTS_INBOX_PAGE_SIZE,
  shouldUseAlertsInboxDemoSample,
} from "@/app/(operator)/governance/alerts/_sections/load-alerts-inbox-page-model";
import type { AlertRecord } from "@/types/alerts";

export type AlertsInboxPageQueryResult = {
  readonly items: AlertRecord[];
  readonly nextCursor: string | null;
  readonly hasMore: boolean;
  readonly loadFailure: ApiLoadFailureState | null;
};

export async function fetchAlertsInboxPage(
  statusFilter: string | null,
  cursor: string | null,
): Promise<AlertsInboxPageQueryResult> {
  try {
    const data = await listAlertsCursor(statusFilter, ALERTS_INBOX_PAGE_SIZE, cursor);
    if (shouldUseAlertsInboxDemoSample(statusFilter, cursor, data)) {
      return { items: [tryStaticDemoAlertInboxRow()], nextCursor: null, hasMore: false, loadFailure: null };
    }

    return { items: data.items, nextCursor: data.nextCursor, hasMore: data.hasMore, loadFailure: null };
  } catch (error) {
    if (shouldUseAlertsInboxDemoSample(statusFilter, cursor)) {
      return { items: [tryStaticDemoAlertInboxRow()], nextCursor: null, hasMore: false, loadFailure: null };
    }

    return { items: [], nextCursor: null, hasMore: false, loadFailure: toApiLoadFailure(error) };
  }
}

export async function fetchAlertsInboxSummary(): Promise<AlertsInboxSummaryCounts> {
  try {
    const summary = await getAlertsInboxSummary();

    return {
      open: summary.openCount,
      acknowledged: summary.acknowledgedCount,
      resolved: summary.resolvedCount,
      blocking: summary.blockingCount,
      lastEvaluatedUtc: summary.lastEvaluatedUtc?.trim() ? summary.lastEvaluatedUtc : null,
    };
  } catch {
    return {
      open: 0,
      acknowledged: 0,
      resolved: 0,
      blocking: 0,
      lastEvaluatedUtc: null,
    };
  }
}

export async function fetchAlertsInboxWorkspaceContext(): Promise<AlertsInboxWorkspaceContext> {
  try {
    const context = await fetchAlertsInboxWorkspaceContextApi();

    return {
      hasReviews: context.hasReviews,
      hasAlertRules: context.hasAlertRules,
      loading: false,
    };
  } catch {
    return {
      hasReviews: false,
      hasAlertRules: false,
      loading: false,
    };
  }
}
