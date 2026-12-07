import { ALERTS_INBOX_ALL_STATUSES_VALUE } from "@/app/(operator)/governance/alerts/_sections/load-alerts-inbox-page-model";
import { GOVERNANCE_ALERTS_PATH } from "@/lib/governance/governance-route-paths";
import { buildOperatorHrefFromSearch } from "@/lib/operator/operator-url-href-from-search";

export const ALERTS_INBOX_STATUS_PARAM = "status";

const ALERTS_INBOX_STATUS_CHIP_OPTIONS = [
  ALERTS_INBOX_ALL_STATUSES_VALUE,
  "Open",
  "Acknowledged",
  "Resolved",
  "Suppressed",
] as const;

export { ALERTS_INBOX_STATUS_CHIP_OPTIONS };

export type AlertsInboxStatusChipValue = (typeof ALERTS_INBOX_STATUS_CHIP_OPTIONS)[number];

export const ALERTS_INBOX_STATUS_CHIP_LABELS: Record<AlertsInboxStatusChipValue, string> = {
  [ALERTS_INBOX_ALL_STATUSES_VALUE]: "All",
  Open: "Open",
  Acknowledged: "Acknowledged",
  Resolved: "Resolved",
  Suppressed: "Suppressed",
};

function resolveAlertsInboxStatusChipValue(raw: string): AlertsInboxStatusChipValue | null {
  const normalized = raw.trim().toLowerCase();

  if (normalized.length === 0) {
    return null;
  }

  if (normalized === "all") {
    return ALERTS_INBOX_ALL_STATUSES_VALUE;
  }

  for (const option of ALERTS_INBOX_STATUS_CHIP_OPTIONS) {
    if (option.toLowerCase() === normalized) {
      return option;
    }
  }

  return null;
}

export function parseAlertsInboxStatusFromSearch(raw: string | null | undefined): string {
  const trimmed = raw?.trim() ?? "";

  if (trimmed.length === 0) {
    return "Open";
  }

  const resolved = resolveAlertsInboxStatusChipValue(trimmed);

  if (resolved !== null) {
    return resolved;
  }

  return "Open";
}

export function alertsInboxStatusHrefFromSearch(currentSearch: string, status: string): string {
  return buildOperatorHrefFromSearch(currentSearch, GOVERNANCE_ALERTS_PATH, {
    selectionSwitch: { kind: "disclosure-only" },
    mutate: (params) => {
    params.delete("cursor");

    if (status === "Open") {
      params.delete(ALERTS_INBOX_STATUS_PARAM);
    } else {
      params.set(ALERTS_INBOX_STATUS_PARAM, status);
    }
    },
  });
}
