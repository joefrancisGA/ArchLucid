import type { RunDetailFindingsFilterKind, RunDetailFindingsSortKind } from "@/components/findings/run-detail-findings-toolbar-presentation";
import type { FindingJobView } from "@/lib/findings/finding-job-view";
import {
  findingsGroundingFilterHrefFromSearch,
  findingsOriginFilterHrefFromSearch,
} from "@/lib/findings/findings-provenance-url";
import type { FindingGroundingFilter, FindingOriginFilter } from "@/lib/findings/finding-trust-triage";
import type { ReviewFindingsClassificationBandId } from "@/lib/findings/review-detail-findings-classification-band";
import { reviewFindingsJobViewHrefFromSearch } from "@/lib/findings/review-findings-job-view-url";
import { reviewFindingsToolbarFilterHrefFromSearch } from "@/lib/findings/review-findings-toolbar-filter-url";
import {
  reviewFindingsDomainFilterHrefFromSearch,
  reviewFindingsOwnerFilterHrefFromSearch,
} from "@/lib/findings/review-findings-toolbar-field-filters-url";
import { reviewFindingsToolbarSearchHrefFromSearch } from "@/lib/findings/review-findings-toolbar-search-url";
import { reviewFindingsToolbarSortHrefFromSearch } from "@/lib/findings/review-findings-toolbar-sort-url";
import { reviewFindingsVisibilityHrefFromSearch } from "@/lib/findings/review-findings-visibility-url";

import type { ReviewFindingsLastVisitV1 } from "./review-findings-last-visit-storage";
import {
  FINDING_INSIGHT_DENSITY_OPEN_PARAM,
  parseFindingInsightDensityOpenFromSearch,
} from "@/lib/findings/finding-insight-density-disclosure-url";
import {
  FINDING_EVIDENCE_GRAPH_PRESENTATION_PARAM,
  FINDING_EVIDENCE_GRAPH_VIEW_PARAM,
  parseFindingEvidenceGraphPresentationFromSearch,
  parseFindingEvidenceGraphViewFromSearch,
} from "@/lib/findings/finding-evidence-graph-view-url";
import {
  FINDINGS_WHAT_IF_IDS_PARAM,
  FINDINGS_WHAT_IF_PARAM,
  parseFindingsWhatIfEnabledFromSearch,
  parseFindingsWhatIfIdsFromSearch,
} from "@/lib/findings/findings-what-if-analysis-url";
import { FINDINGS_FILTER_PANEL_OPEN_PARAM, parseFindingsFilterPanelOpenFromSearch } from "@/lib/findings/run-detail-findings-filter-disclosure-url";
import { buildOperatorHrefFromSearch } from "@/lib/operator/operator-url-href-from-search";

export const REVIEW_FINDINGS_CLASSIFICATION_BAND_PARAM = "findingsBand";

/** Query keys that may appear alone while last-visit toolbar restore still runs (tab/selection chrome only). */
const REVIEW_FINDINGS_LAST_VISIT_BARE_QUERY_PARAM_IDS = new Set<string>([
  "reviewTab",
  "findingId",
  "diagramFindingId",
  "workbenchFocus",
  "presenter",
  "archTab",
]);

export function parseReviewFindingsClassificationBandFromSearch(
  raw: string | null | undefined,
): ReviewFindingsClassificationBandId {
  if (raw === "checklist" || raw === "all" || raw === "uncited") {
    return raw;
  }

  return "decision-grade";
}

export function reviewFindingsClassificationBandHrefFromSearch(
  currentSearch: string,
  pathname: string,
  band: ReviewFindingsClassificationBandId,
): string {
  return buildOperatorHrefFromSearch(currentSearch, pathname, {
    selectionSwitch: { kind: "disclosure-only" },
    mutate: (params) => {

    if (band === "decision-grade") {
      params.delete(REVIEW_FINDINGS_CLASSIFICATION_BAND_PARAM);
    } else {
      params.set(REVIEW_FINDINGS_CLASSIFICATION_BAND_PARAM, band);
    }
    },
  });
}

export function buildReviewFindingsLastVisitHref(
  pathname: string,
  currentSearch: string,
  lastVisit: ReviewFindingsLastVisitV1,
): string {
  let href = reviewFindingsToolbarFilterHrefFromSearch(currentSearch, pathname, lastVisit.filter);
  const searchOnly = href.includes("?") ? href.split("?")[1] ?? "" : "";

  href = reviewFindingsJobViewHrefFromSearch(searchOnly, pathname, lastVisit.jobView);
  href = reviewFindingsToolbarSearchHrefFromSearch(
    href.includes("?") ? href.split("?")[1] ?? "" : "",
    pathname,
    lastVisit.searchQuery,
  );
  href = reviewFindingsOwnerFilterHrefFromSearch(
    href.includes("?") ? href.split("?")[1] ?? "" : "",
    pathname,
    lastVisit.ownerFilter,
  );
  href = reviewFindingsDomainFilterHrefFromSearch(
    href.includes("?") ? href.split("?")[1] ?? "" : "",
    pathname,
    lastVisit.domainFilter,
  );
  href = findingsOriginFilterHrefFromSearch(
    href.includes("?") ? href.split("?")[1] ?? "" : "",
    pathname,
    lastVisit.originFilter,
  );
  href = findingsGroundingFilterHrefFromSearch(
    href.includes("?") ? href.split("?")[1] ?? "" : "",
    pathname,
    lastVisit.groundingFilter,
  );
  href = reviewFindingsToolbarSortHrefFromSearch(
    href.includes("?") ? href.split("?")[1] ?? "" : "",
    pathname,
    lastVisit.sort,
  );
  href = reviewFindingsClassificationBandHrefFromSearch(
    href.includes("?") ? href.split("?")[1] ?? "" : "",
    pathname,
    lastVisit.classificationBand,
  );

  return reviewFindingsVisibilityHrefFromSearch(
    href.includes("?") ? href.split("?")[1] ?? "" : "",
    {
      showLowConfidence: false,
      showAdvisory: false,
      hideGenericLowDensity: lastVisit.hideGenericLowDensity,
    },
    pathname,
  );
}

export function reviewFindingsLastVisitHasUrlParams(searchParams: URLSearchParams): boolean {
  if (
    searchParams.has("findingsFilter") ||
    searchParams.has("findingJobView") ||
    searchParams.has("q") ||
    searchParams.has("owner") ||
    searchParams.has("domain") ||
    searchParams.has("origin") ||
    searchParams.has("grounding") ||
    searchParams.has("findingsSort") ||
    searchParams.has(REVIEW_FINDINGS_CLASSIFICATION_BAND_PARAM) ||
    searchParams.has("showLow") ||
    searchParams.has("showAdvisory") ||
    searchParams.has("hideGeneric")
  ) {
    return true;
  }

  if (parseFindingsFilterPanelOpenFromSearch(searchParams.get(FINDINGS_FILTER_PANEL_OPEN_PARAM)) !== null) {
    return true;
  }

  if (parseFindingInsightDensityOpenFromSearch(searchParams.get(FINDING_INSIGHT_DENSITY_OPEN_PARAM))) {
    return true;
  }

  if (
    parseFindingsWhatIfEnabledFromSearch(searchParams.get(FINDINGS_WHAT_IF_PARAM))
    || parseFindingsWhatIfIdsFromSearch(searchParams.get(FINDINGS_WHAT_IF_IDS_PARAM)).length > 0
  ) {
    return true;
  }

  if (
    parseFindingEvidenceGraphViewFromSearch(searchParams.get(FINDING_EVIDENCE_GRAPH_VIEW_PARAM)) !== null
    || parseFindingEvidenceGraphPresentationFromSearch(
      searchParams.get(FINDING_EVIDENCE_GRAPH_PRESENTATION_PARAM),
    ) !== null
  ) {
    return true;
  }

  for (const key of searchParams.keys()) {
    if (!REVIEW_FINDINGS_LAST_VISIT_BARE_QUERY_PARAM_IDS.has(key)) {
      return true;
    }
  }

  return false;
}
