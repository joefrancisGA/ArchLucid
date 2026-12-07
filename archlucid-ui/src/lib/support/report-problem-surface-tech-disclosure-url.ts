import { buildOperatorHrefFromSearch } from "@/lib/operator/operator-url-href-from-search";
import { REPORT_PROBLEM_V1_SURFACES } from "@/lib/report-problem-surfaces";

export const REPORT_PROBLEM_SURFACE_TECH_KEY_PARAM = "reportProblemSurfaceTechKey";

const REPORT_PROBLEM_V1_SURFACE_IDS = new Set(REPORT_PROBLEM_V1_SURFACES.map((surface) => surface.id));

export function isReportProblemSurfaceTechKey(surfaceId: string): boolean {
  return REPORT_PROBLEM_V1_SURFACE_IDS.has(surfaceId.trim());
}

export function parseReportProblemSurfaceTechKeyFromSearch(raw: string | null | undefined): string {
  if (raw === null || raw === undefined) {
    return "";
  }

  const trimmed = raw.trim();

  if (trimmed.length === 0) {
    return "";
  }

  return isReportProblemSurfaceTechKey(trimmed) ? trimmed : "";
}

/** True when the search param is present but does not match a registry surface id. */
export function isRejectedReportProblemSurfaceTechKeyFromSearch(raw: string | null | undefined): boolean {
  if (raw === null || raw === undefined) {
    return false;
  }

  const trimmed = raw.trim();

  return trimmed.length > 0 && !isReportProblemSurfaceTechKey(trimmed);
}

export function reportProblemSurfaceTechDisclosureHrefFromSearch(
  currentSearch: string,
  surfaceId: string | null,
  pathname: string,
): string {
  return buildOperatorHrefFromSearch(currentSearch, pathname, {
    selectionSwitch: { kind: "disclosure-only" },
    mutate: (params) => {
    const trimmed = (surfaceId ?? "").trim();

    if (trimmed.length === 0) {
      params.delete(REPORT_PROBLEM_SURFACE_TECH_KEY_PARAM);
    } else {
      params.set(REPORT_PROBLEM_SURFACE_TECH_KEY_PARAM, trimmed);
    }
    },
  });
}
