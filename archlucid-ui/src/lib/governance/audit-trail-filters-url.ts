import { GOVERNANCE_AUDIT_PATH } from "@/lib/governance/governance-route-paths";
import { AUDIT_TRAIL_CURSOR_PARAM } from "@/lib/governance/audit-trail-cursor-url";
import { AUDIT_TRAIL_FROM_PARAM, AUDIT_TRAIL_TO_PARAM } from "@/lib/governance/audit-trail-custom-date-url";
import { AUDIT_TRAIL_DATE_RANGE_PARAM } from "@/lib/governance/audit-trail-date-range-url";
import { AUDIT_TRAIL_RUN_ID_PARAM } from "@/lib/governance/audit-trail-run-id-url";
import { normalizeGovernanceFilterSearchToken } from "@/lib/governance/governance-filter-search-token";
import { buildOperatorHrefFromSearch } from "@/lib/operator/operator-url-href-from-search";

export const AUDIT_TRAIL_ACTION_PARAM = "action";
export const AUDIT_TRAIL_ACTOR_PARAM = "actor";
export const AUDIT_TRAIL_SEARCH_PARAM = "q";

export function parseAuditTrailActionFromSearch(raw: string | null | undefined): string {
  if (raw === null || raw === undefined) {
    return "";
  }

  return normalizeGovernanceFilterSearchToken(raw);
}

export function parseAuditTrailActorFromSearch(raw: string | null | undefined): string {
  if (raw === null || raw === undefined) {
    return "";
  }

  return normalizeGovernanceFilterSearchToken(raw);
}

export function parseAuditTrailSearchQueryFromSearch(raw: string | null | undefined): string {
  if (raw === null || raw === undefined) {
    return "";
  }

  return normalizeGovernanceFilterSearchToken(raw);
}

export function auditTrailActionHrefFromSearch(
  currentSearch: string,
  action: string,
  pathname: string = GOVERNANCE_AUDIT_PATH,
): string {
  return buildOperatorHrefFromSearch(currentSearch, pathname, {
    selectionSwitch: { kind: "disclosure-only" },
    mutate: (params) => {
    const normalized = normalizeGovernanceFilterSearchToken(action);

    if (normalized.length === 0) {
      params.delete(AUDIT_TRAIL_ACTION_PARAM);
    } else {
      params.set(AUDIT_TRAIL_ACTION_PARAM, normalized);
    }
    },
  });
}

export function auditTrailActorHrefFromSearch(
  currentSearch: string,
  actor: string,
  pathname: string = GOVERNANCE_AUDIT_PATH,
): string {
  return buildOperatorHrefFromSearch(currentSearch, pathname, {
    selectionSwitch: { kind: "disclosure-only" },
    mutate: (params) => {
    const normalized = normalizeGovernanceFilterSearchToken(actor);

    if (normalized.length === 0) {
      params.delete(AUDIT_TRAIL_ACTOR_PARAM);
    } else {
      params.set(AUDIT_TRAIL_ACTOR_PARAM, normalized);
    }
    },
  });
}

export function auditTrailSearchHrefFromSearch(
  currentSearch: string,
  query: string,
  pathname: string = GOVERNANCE_AUDIT_PATH,
): string {
  return buildOperatorHrefFromSearch(currentSearch, pathname, {
    selectionSwitch: { kind: "disclosure-only" },
    mutate: (params) => {
    const normalized = normalizeGovernanceFilterSearchToken(query);

    if (normalized.length === 0) {
      params.delete(AUDIT_TRAIL_SEARCH_PARAM);
    } else {
      params.set(AUDIT_TRAIL_SEARCH_PARAM, normalized);
    }
    },
  });
}

export function auditTrailClearSearchHrefFromSearch(
  currentSearch: string,
  pathname: string = GOVERNANCE_AUDIT_PATH,
): string {
  return auditTrailSearchHrefFromSearch(currentSearch, "", pathname);
}

export function auditTrailClearFiltersHrefFromSearch(
  currentSearch: string,
  pathname: string = GOVERNANCE_AUDIT_PATH,
): string {
  return buildOperatorHrefFromSearch(currentSearch, pathname, {
    selectionSwitch: { kind: "disclosure-only" },
    mutate: (params) => {
      params.delete(AUDIT_TRAIL_ACTION_PARAM);
      params.delete(AUDIT_TRAIL_ACTOR_PARAM);
      params.delete(AUDIT_TRAIL_SEARCH_PARAM);
      params.delete(AUDIT_TRAIL_DATE_RANGE_PARAM);
      params.delete(AUDIT_TRAIL_FROM_PARAM);
      params.delete(AUDIT_TRAIL_TO_PARAM);
      params.delete(AUDIT_TRAIL_RUN_ID_PARAM);
      params.delete(AUDIT_TRAIL_CURSOR_PARAM);
    },
  });
}
