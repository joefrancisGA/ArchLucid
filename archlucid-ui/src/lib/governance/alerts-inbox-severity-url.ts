import { GOVERNANCE_ALERTS_PATH } from "@/lib/governance/governance-route-paths";
import { buildOperatorHrefFromSearch } from "@/lib/operator/operator-url-href-from-search";

export const ALERTS_INBOX_SEVERITY_PARAM = "severity";

export const ALERTS_INBOX_SEVERITY_CHIP_OPTIONS = [
  "Critical",
  "High",
  "Medium",
  "Warning",
] as const;

export type AlertsInboxSeverityChipValue = (typeof ALERTS_INBOX_SEVERITY_CHIP_OPTIONS)[number];

function resolveAlertsInboxSeverityChipValue(raw: string): AlertsInboxSeverityChipValue | null {
  const normalized = raw.trim().toLowerCase();

  if (normalized.length === 0) {
    return null;
  }

  for (const option of ALERTS_INBOX_SEVERITY_CHIP_OPTIONS) {
    if (option.toLowerCase() === normalized) {
      return option;
    }
  }

  return null;
}

export function parseAlertsInboxSeverityFromSearch(raw: string | null | undefined): string {
  if (raw === null || raw === undefined) {
    return "";
  }

  const resolved = resolveAlertsInboxSeverityChipValue(raw);

  if (resolved === null) {
    return "";
  }

  return resolved;
}

export function alertsInboxSeverityHrefFromSearch(currentSearch: string, severity: string): string {
  return buildOperatorHrefFromSearch(currentSearch, GOVERNANCE_ALERTS_PATH, {
    selectionSwitch: { kind: "disclosure-only" },
    mutate: (params) => {
    params.delete("cursor");
    const trimmed = severity.trim();

    if (trimmed.length === 0) {
      params.delete(ALERTS_INBOX_SEVERITY_PARAM);
    } else {
      params.set(ALERTS_INBOX_SEVERITY_PARAM, trimmed);
    }
    },
  });
}
