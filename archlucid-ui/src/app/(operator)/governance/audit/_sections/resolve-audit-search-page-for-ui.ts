import type { AuditEvent, CursorPagedResponse } from "@/lib/api";
import {
  getDemoSampleAuditTrailEvents,
  shouldInjectDemoAuditSample,
  shouldPreferCuratedAuditTrailForBuyerShell,
} from "@/lib/demo-audit-sample-events";
import { isDemoStrictNavigationRedirectsBypassedForE2E } from "@/lib/demo-ui-env";
import { shouldMergeOperatorDemoAlertSample } from "@/lib/operator/operator-static-demo";

import type { AuditFilterFields } from "./audit-page-helpers";

export type AuditSearchUiSlice = {
  readonly events: AuditEvent[];
  readonly hasMoreResults: boolean;
  readonly auditNextCursor: string | null;
};

function shouldApplyAuditDemoSamplePolicy(): boolean {
  return shouldMergeOperatorDemoAlertSample() || isDemoStrictNavigationRedirectsBypassedForE2E();
}

/** Maps API paging + demo merge policy into the event list / cursor state shown in the audit UI. */
export function resolveAuditSearchPageForUi(
  page: CursorPagedResponse<AuditEvent>,
  filters: AuditFilterFields,
  options?: { readonly continuation?: boolean },
): AuditSearchUiSlice {
  if (options?.continuation) {
    return { events: page.items, hasMoreResults: page.hasMore, auditNextCursor: page.nextCursor ?? null };
  }

  const demoAllowed = shouldApplyAuditDemoSamplePolicy();
  const curatedBuyer =
    demoAllowed && shouldPreferCuratedAuditTrailForBuyerShell(filters);
  const injectEmptyOnly =
    demoAllowed && shouldInjectDemoAuditSample(filters) && page.items.length === 0 && !page.hasMore && !page.nextCursor;
  const useDemoRows = curatedBuyer || injectEmptyOnly;

  if (useDemoRows) {
    return {
      events: getDemoSampleAuditTrailEvents(),
      hasMoreResults: false,
      auditNextCursor: null,
    };
  }

  return {
    events: page.items,
    hasMoreResults: page.hasMore,
    auditNextCursor: page.nextCursor ?? null,
  };
}

/** When a search fails, operator demo shells may still show curated sample rows. */
export function shouldInjectAuditDemoOnSearchError(filters: AuditFilterFields): boolean {
  return shouldApplyAuditDemoSamplePolicy() && shouldInjectDemoAuditSample(filters);
}
