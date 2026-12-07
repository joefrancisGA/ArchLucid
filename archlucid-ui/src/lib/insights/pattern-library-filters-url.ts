import { PATTERN_LIBRARY_PATH } from "@/lib/pattern-library-route";
import { buildOperatorHrefFromSearch } from "@/lib/operator/operator-url-href-from-search";
import type {
  PatternAdoptionSignal,
  PatternDataSourceFilter,
  PatternDomainFilter,
  PatternGovernanceSignal,
  PatternPlatformFilter,
  PatternRiskSignal,
  PatternTimeRangeFilter,
  PatternTypeFilter,
} from "@/lib/pattern-library-types";

export const PATTERN_LIBRARY_SEARCH_PARAM = "q";
export const PATTERN_LIBRARY_DOMAIN_PARAM = "domain";
export const PATTERN_LIBRARY_PLATFORM_PARAM = "platform";
export const PATTERN_LIBRARY_TYPE_PARAM = "type";
export const PATTERN_LIBRARY_RISK_PARAM = "risk";
export const PATTERN_LIBRARY_ADOPTION_PARAM = "adoption";
export const PATTERN_LIBRARY_TIME_PARAM = "time";
export const PATTERN_LIBRARY_GOVERNANCE_PARAM = "governance";
export const PATTERN_LIBRARY_SOURCE_PARAM = "source";

const PATTERN_DOMAIN_IDS = new Set<string>([
  "All domains",
  "Financial services",
  "Healthcare",
  "Public sector",
  "SaaS",
  "General",
  "Internal enterprise",
  "Other",
]);

const PATTERN_PLATFORM_IDS = new Set<string>([
  "All platforms",
  "AWS",
  "Azure",
  "GCP",
  "Multi-cloud",
  "Evidence-only",
]);

const PATTERN_TYPE_IDS = new Set<string>([
  "All types",
  "Connectivity",
  "Application",
  "Data",
  "Integration",
  "Security",
  "AI and knowledge",
  "Resilience",
  "Migration",
]);

const PATTERN_RISK_IDS = new Set<string>(["All risks", "Low", "Moderate", "High"]);

const PATTERN_ADOPTION_IDS = new Set<string>(["All adoption", "Common", "Emerging", "Rare", "Declining"]);

const PATTERN_TIME_IDS = new Set<string>(["All time", "Last 90 days", "Last 12 months"]);

const PATTERN_GOVERNANCE_IDS = new Set<string>([
  "All policy areas",
  "Usually approved",
  "Often requires exception",
  "Needs evidence",
  "Frequently flagged",
]);

const PATTERN_SOURCE_IDS = new Set<string>(["All sources", "Sample data", "Anonymized aggregate"]);

export function parsePatternLibrarySearchQuery(raw: string | null | undefined): string {
  if (raw === null || raw === undefined) {
    return "";
  }

  return raw;
}

export function parsePatternLibraryDomainFromSearch(raw: string | null | undefined): PatternDomainFilter {
  if (raw === null || raw === undefined) {
    return "All domains";
  }

  const trimmed = raw.trim();

  if (!PATTERN_DOMAIN_IDS.has(trimmed)) {
    return "All domains";
  }

  return trimmed as PatternDomainFilter;
}

export function parsePatternLibraryPlatformFromSearch(raw: string | null | undefined): PatternPlatformFilter {
  if (raw === null || raw === undefined) {
    return "All platforms";
  }

  const trimmed = raw.trim();

  if (!PATTERN_PLATFORM_IDS.has(trimmed)) {
    return "All platforms";
  }

  return trimmed as PatternPlatformFilter;
}

export function patternLibrarySearchHrefFromSearch(
  currentSearch: string,
  query: string,
  pathname: string = PATTERN_LIBRARY_PATH,
): string {
  return buildOperatorHrefFromSearch(currentSearch, pathname, {
    selectionSwitch: { kind: "disclosure-only" },
    mutate: (params) => {
    const trimmed = query.trim();

    if (trimmed.length === 0) {
      params.delete(PATTERN_LIBRARY_SEARCH_PARAM);
    } else {
      params.set(PATTERN_LIBRARY_SEARCH_PARAM, trimmed);
    }
    },
  });
}

export function patternLibraryClearSearchHrefFromSearch(
  currentSearch: string,
  pathname: string = PATTERN_LIBRARY_PATH,
): string {
  return patternLibrarySearchHrefFromSearch(currentSearch, "", pathname);
}

/** Merges a pending (not yet debounced-to-URL) search query into committed search for filter-chip hrefs. */
export function patternLibraryChipHrefSearchFromCommittedAndPendingQuery(
  committedSearch: string,
  pendingQuery: string,
): string {
  const params = new URLSearchParams(committedSearch);
  const trimmed = pendingQuery.trim();

  if (trimmed.length === 0) {
    params.delete(PATTERN_LIBRARY_SEARCH_PARAM);
  } else {
    params.set(PATTERN_LIBRARY_SEARCH_PARAM, trimmed);
  }

  return params.toString();
}

export function patternLibraryDomainHrefFromSearch(
  currentSearch: string,
  domain: PatternDomainFilter,
  pathname: string = PATTERN_LIBRARY_PATH,
): string {
  return buildOperatorHrefFromSearch(currentSearch, pathname, {
    selectionSwitch: { kind: "disclosure-only" },
    mutate: (params) => {

    if (domain === "All domains") {
      params.delete(PATTERN_LIBRARY_DOMAIN_PARAM);
    } else {
      params.set(PATTERN_LIBRARY_DOMAIN_PARAM, domain);
    }
    },
  });
}

export function patternLibraryPlatformHrefFromSearch(
  currentSearch: string,
  platform: PatternPlatformFilter,
  pathname: string = PATTERN_LIBRARY_PATH,
): string {
  return buildOperatorHrefFromSearch(currentSearch, pathname, {
    selectionSwitch: { kind: "disclosure-only" },
    mutate: (params) => {

    if (platform === "All platforms") {
      params.delete(PATTERN_LIBRARY_PLATFORM_PARAM);
    } else {
      params.set(PATTERN_LIBRARY_PLATFORM_PARAM, platform);
    }
    },
  });
}

export function parsePatternLibraryTypeFromSearch(raw: string | null | undefined): PatternTypeFilter {
  if (raw === null || raw === undefined) {
    return "All types";
  }

  const trimmed = raw.trim();

  if (!PATTERN_TYPE_IDS.has(trimmed)) {
    return "All types";
  }

  return trimmed as PatternTypeFilter;
}

export function parsePatternLibraryRiskFromSearch(
  raw: string | null | undefined,
): PatternRiskSignal | "All risks" {
  if (raw === null || raw === undefined) {
    return "All risks";
  }

  const trimmed = raw.trim();

  if (!PATTERN_RISK_IDS.has(trimmed)) {
    return "All risks";
  }

  return trimmed as PatternRiskSignal | "All risks";
}

export function patternLibraryTypeHrefFromSearch(
  currentSearch: string,
  patternType: PatternTypeFilter,
  pathname: string = PATTERN_LIBRARY_PATH,
): string {
  return buildOperatorHrefFromSearch(currentSearch, pathname, {
    selectionSwitch: { kind: "disclosure-only" },
    mutate: (params) => {

    if (patternType === "All types") {
      params.delete(PATTERN_LIBRARY_TYPE_PARAM);
    } else {
      params.set(PATTERN_LIBRARY_TYPE_PARAM, patternType);
    }
    },
  });
}

export function patternLibraryRiskHrefFromSearch(
  currentSearch: string,
  risk: PatternRiskSignal | "All risks",
  pathname: string = PATTERN_LIBRARY_PATH,
): string {
  return buildOperatorHrefFromSearch(currentSearch, pathname, {
    selectionSwitch: { kind: "disclosure-only" },
    mutate: (params) => {

    if (risk === "All risks") {
      params.delete(PATTERN_LIBRARY_RISK_PARAM);
    } else {
      params.set(PATTERN_LIBRARY_RISK_PARAM, risk);
    }
    },
  });
}

export function parsePatternLibraryAdoptionFromSearch(
  raw: string | null | undefined,
): PatternAdoptionSignal | "All adoption" {
  if (raw === null || raw === undefined) {
    return "All adoption";
  }

  const trimmed = raw.trim();

  if (!PATTERN_ADOPTION_IDS.has(trimmed)) {
    return "All adoption";
  }

  return trimmed as PatternAdoptionSignal | "All adoption";
}

export function parsePatternLibraryTimeRangeFromSearch(raw: string | null | undefined): PatternTimeRangeFilter {
  if (raw === null || raw === undefined) {
    return "All time";
  }

  const trimmed = raw.trim();

  if (!PATTERN_TIME_IDS.has(trimmed)) {
    return "All time";
  }

  return trimmed as PatternTimeRangeFilter;
}

export function patternLibraryAdoptionHrefFromSearch(
  currentSearch: string,
  adoption: PatternAdoptionSignal | "All adoption",
  pathname: string = PATTERN_LIBRARY_PATH,
): string {
  return buildOperatorHrefFromSearch(currentSearch, pathname, {
    selectionSwitch: { kind: "disclosure-only" },
    mutate: (params) => {

    if (adoption === "All adoption") {
      params.delete(PATTERN_LIBRARY_ADOPTION_PARAM);
    } else {
      params.set(PATTERN_LIBRARY_ADOPTION_PARAM, adoption);
    }
    },
  });
}

export function patternLibraryTimeRangeHrefFromSearch(
  currentSearch: string,
  timeRange: PatternTimeRangeFilter,
  pathname: string = PATTERN_LIBRARY_PATH,
): string {
  return buildOperatorHrefFromSearch(currentSearch, pathname, {
    selectionSwitch: { kind: "disclosure-only" },
    mutate: (params) => {

    if (timeRange === "All time") {
      params.delete(PATTERN_LIBRARY_TIME_PARAM);
    } else {
      params.set(PATTERN_LIBRARY_TIME_PARAM, timeRange);
    }
    },
  });
}

export function parsePatternLibraryGovernanceFromSearch(
  raw: string | null | undefined,
): PatternGovernanceSignal | "All policy areas" {
  if (raw === null || raw === undefined) {
    return "All policy areas";
  }

  const trimmed = raw.trim();

  if (!PATTERN_GOVERNANCE_IDS.has(trimmed)) {
    return "All policy areas";
  }

  return trimmed as PatternGovernanceSignal | "All policy areas";
}

export function parsePatternLibraryDataSourceFromSearch(raw: string | null | undefined): PatternDataSourceFilter {
  if (raw === null || raw === undefined) {
    return "All sources";
  }

  const trimmed = raw.trim();

  if (!PATTERN_SOURCE_IDS.has(trimmed)) {
    return "All sources";
  }

  return trimmed as PatternDataSourceFilter;
}

export function patternLibraryGovernanceHrefFromSearch(
  currentSearch: string,
  governance: PatternGovernanceSignal | "All policy areas",
  pathname: string = PATTERN_LIBRARY_PATH,
): string {
  return buildOperatorHrefFromSearch(currentSearch, pathname, {
    selectionSwitch: { kind: "disclosure-only" },
    mutate: (params) => {

    if (governance === "All policy areas") {
      params.delete(PATTERN_LIBRARY_GOVERNANCE_PARAM);
    } else {
      params.set(PATTERN_LIBRARY_GOVERNANCE_PARAM, governance);
    }
    },
  });
}

export function patternLibraryDataSourceHrefFromSearch(
  currentSearch: string,
  dataSource: PatternDataSourceFilter,
  pathname: string = PATTERN_LIBRARY_PATH,
): string {
  return buildOperatorHrefFromSearch(currentSearch, pathname, {
    selectionSwitch: { kind: "disclosure-only" },
    mutate: (params) => {

    if (dataSource === "All sources") {
      params.delete(PATTERN_LIBRARY_SOURCE_PARAM);
    } else {
      params.set(PATTERN_LIBRARY_SOURCE_PARAM, dataSource);
    }
    },
  });
}
