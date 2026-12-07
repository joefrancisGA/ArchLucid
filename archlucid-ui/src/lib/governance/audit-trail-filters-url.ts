import { GOVERNANCE_AUDIT_PATH } from "@/lib/governance/governance-route-paths";
import { AUDIT_TRAIL_CURSOR_PARAM } from "@/lib/governance/audit-trail-cursor-url";
import { AUDIT_TRAIL_FROM_PARAM, AUDIT_TRAIL_TO_PARAM } from "@/lib/governance/audit-trail-custom-date-url";
import { AUDIT_TRAIL_DATE_RANGE_PARAM } from "@/lib/governance/audit-trail-date-range-url";
import { AUDIT_TRAIL_RUN_ID_PARAM } from "@/lib/governance/audit-trail-run-id-url";
import { buildOperatorHrefFromSearch } from "@/lib/operator/operator-url-href-from-search";

export const AUDIT_TRAIL_ACTION_PARAM = "action";
export const AUDIT_TRAIL_ACTOR_PARAM = "actor";
export const AUDIT_TRAIL_SEARCH_PARAM = "q";

const AUDIT_TRAIL_FILTER_INVISIBLE_FORMAT_CHARS = /[\u200B-\u200D\u2060\uFEFF]/gu;

function normalizeAuditTrailFilterToken(raw: string): string {
  return raw.replace(AUDIT_TRAIL_FILTER_INVISIBLE_FORMAT_CHARS, "").trim();
}

export function parseAuditTrailActionFromSearch(raw: string | null | undefined): string {
  if (raw === null || raw === undefined) {
    return "";
  }

  return normalizeAuditTrailFilterToken(raw);
}

export function parseAuditTrailActorFromSearch(raw: string | null | undefined): string {
  if (raw === null || raw === undefined) {
    return "";
  }

  return normalizeAuditTrailFilterToken(raw);
}

export function parseAuditTrailSearchQueryFromSearch(raw: string | null | undefined): string {
  if (raw === null || raw === undefined) {
    return "";
  }

  return normalizeAuditTrailFilterToken(raw);
}

export function auditTrailActionHrefFromSearch(
  currentSearch: string,
  action: string,
  pathname: string = GOVERNANCE_AUDIT_PATH,
): string {
  return buildOperatorHrefFromSearch(currentSearch, pathname, {
    selectionSwitch: { kind: "disclosure-only" },
    mutate: (params) => {
    const trimmed = action.trim();

    if (trimmed.length === 0) {
      params.delete(AUDIT_TRAIL_ACTION_PARAM);
    } else {
      params.set(AUDIT_TRAIL_ACTION_PARAM, trimmed);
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
    const trimmed = actor.trim();

    if (trimmed.length === 0) {
      params.delete(AUDIT_TRAIL_ACTOR_PARAM);
    } else {
      params.set(AUDIT_TRAIL_ACTOR_PARAM, trimmed);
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
    const trimmed = query.trim();

    if (trimmed.length === 0) {
      params.delete(AUDIT_TRAIL_SEARCH_PARAM);
    } else {
      params.set(AUDIT_TRAIL_SEARCH_PARAM, trimmed);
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
