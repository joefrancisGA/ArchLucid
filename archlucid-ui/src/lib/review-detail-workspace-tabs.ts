import { resolveArchitectureReviewHref, reviewDetailPath } from "@/lib/architecture/architecture-routes";
import { RUN_DETAIL_SECTION_TAB } from "@/lib/runs/run-detail-section-tab-map";
import { resolveUnifiedReviewWorkspaceTab, ARCH_TAB_TO_REVIEW_TAB } from "@/lib/unified-review-workspace-tabs";

export const REVIEW_DETAIL_TAB_PARAM = "reviewTab" as const;

export const REVIEW_DETAIL_FINDING_PARAM = "findingId" as const;

export const REVIEW_DETAIL_WORKBENCH_FOCUS_PARAM = "workbenchFocus" as const;

/** Legacy alias hydrated into {@link REVIEW_DETAIL_FINDING_PARAM} (LS-01). */
const ARCHITECTURE_DIAGRAM_FINDING_PARAM = "diagramFindingId" as const;

/** Legacy custom event name; URL sync now uses popstate only (no dispatch). */
export const REVIEW_DETAIL_URL_CHANGED_EVENT = "archlucid:review-detail-url-changed" as const;

export const REVIEW_WORKBENCH_FOCUS_COLUMN_IDS = ["architecture", "findings", "evidence"] as const;

export type ReviewWorkbenchFocusColumnId = (typeof REVIEW_WORKBENCH_FOCUS_COLUMN_IDS)[number];

export function isReviewWorkbenchFocusColumnId(
  value: string | null | undefined,
): value is ReviewWorkbenchFocusColumnId {
  if (value === null || value === undefined || value.trim().length === 0) {
    return false;
  }

  return (REVIEW_WORKBENCH_FOCUS_COLUMN_IDS as readonly string[]).includes(value);
}

export function resolveReviewWorkbenchFocusColumn(
  paramValue: string | null | undefined,
): ReviewWorkbenchFocusColumnId | null {
  if (isReviewWorkbenchFocusColumnId(paramValue)) {
    return paramValue;
  }

  return null;
}

export function readPresenterModeFromSearchParams(
  searchParams: Pick<URLSearchParams, "get">,
): boolean {
  return searchParams.get("presenter") === "1";
}

export function readPresenterModeFromWindowLocation(): boolean {
  if (typeof window === "undefined") {
    return false;
  }

  return readPresenterModeFromSearchParams(new URLSearchParams(window.location.search));
}

/** Reads `findingId` from the live address bar (not stale Next.js `useSearchParams`). */
export function readReviewDetailFindingIdFromWindowLocation(): string | null {
  if (typeof window === "undefined") {
    return null;
  }

  const params = new URL(window.location.href).searchParams;
  const trimmed = params.get(REVIEW_DETAIL_FINDING_PARAM)?.trim() ?? "";

  if (trimmed.length > 0) {
    return trimmed;
  }

  const legacyAlias = params.get(ARCHITECTURE_DIAGRAM_FINDING_PARAM)?.trim() ?? "";

  return legacyAlias.length > 0 ? legacyAlias : null;
}

export const REVIEW_DETAIL_TAB_IDS = [
  "overview",
  "findings",
  "evidence",
  "policies",
  "decisions-remediation",
  "review-package",
  "architecture",
  "activity",
] as const;

export type ReviewDetailTabId = (typeof REVIEW_DETAIL_TAB_IDS)[number];

export const REVIEW_DETAIL_DEFAULT_TAB: ReviewDetailTabId = "overview";
/** Clears finding selection when tab navigation leaves findings unless the destination still owns selection. */

/** Sets workbench column focus for workbench destination tabs; clears it for package tabs. */
export function reviewDetailWorkbenchFocusForTabNavigation(
  tabId: ReviewDetailTabId,
): ReviewWorkbenchFocusColumnId | null {
  if (isReviewWorkbenchFocusColumnId(tabId)) {
    return tabId;
  }

  return null;
}
export function reviewDetailFindingIdClearForTabNavigation(
  tabId: ReviewDetailTabId,
): null | undefined {
  if (tabId === "findings" || isReviewWorkbenchFocusColumnId(tabId)) {
    return undefined;
  }

  return null;
}


export const REVIEW_DETAIL_TAB_LABELS: Record<ReviewDetailTabId, string> = {
  overview: "Overview",
  findings: "Findings",
  evidence: "Evidence",
  policies: "Policies and standards",
  "decisions-remediation": "Decisions and remediation",
  "review-package": "Sponsor packet",
  architecture: "Architecture",
  activity: "Activity",
};


export function isReviewDetailTabId(value: string | null | undefined): value is ReviewDetailTabId {
  if (value === null || value === undefined || value.trim().length === 0) {
    return false;
  }

  return (REVIEW_DETAIL_TAB_IDS as readonly string[]).includes(value);
}

export function resolveReviewDetailTab(paramValue: string | null | undefined): ReviewDetailTabId {
  if (isReviewDetailTabId(paramValue)) {
    return paramValue;
  }

  return REVIEW_DETAIL_DEFAULT_TAB;
}

export function resolveReviewDetailTabFromLocation(
  reviewTabValue: string | null | undefined,
  archTabValue: string | null | undefined,
): ReviewDetailTabId {
  return resolveUnifiedReviewWorkspaceTab(reviewTabValue, archTabValue);
}

export function resolveReviewDetailTabFromHash(hash: string | null | undefined): ReviewDetailTabId | null {
  if (hash === null || hash === undefined) {
    return null;
  }

  const normalized = hash.replace(/^#/, "").trim();

  if (normalized.length === 0) {
    return null;
  }

  return RUN_DETAIL_SECTION_TAB[normalized] ?? null;
}

export function buildReviewDetailTabHref(
  runId: string,
  tab: ReviewDetailTabId,
  options?: {
    readonly hash?: string | null;
    readonly findingId?: string | null;
    readonly workbenchFocus?: ReviewWorkbenchFocusColumnId | null;
    readonly presenter?: boolean;
    /** Working nested review workspace base when architecture id is known (AO-33). */
    readonly architectureId?: string | null;
  },
): string {
  const params = new URLSearchParams({ [REVIEW_DETAIL_TAB_PARAM]: tab });
  const findingId = options?.findingId?.trim() ?? "";

  if (findingId.length > 0) {
    params.set(REVIEW_DETAIL_FINDING_PARAM, findingId);
  }

  if (options?.workbenchFocus !== undefined && options.workbenchFocus !== null) {
    params.set(REVIEW_DETAIL_WORKBENCH_FOCUS_PARAM, options.workbenchFocus);
  }

  if (options?.presenter === true) {
    params.set("presenter", "1");
  }

  const base = `${resolveArchitectureReviewHref(runId.trim(), options?.architectureId)}?${params.toString()}`;
  const hash = options?.hash?.trim() ?? "";

  if (hash.length === 0) {
    return base;
  }

  const normalizedHash = hash.startsWith("#") ? hash : `#${hash}`;

  return `${base}${normalizedHash}`;
}

type WriteReviewDetailTabToUrlOptions = {
  readonly hash?: string | null;
  readonly findingId?: string | null;
  readonly workbenchFocus?: ReviewWorkbenchFocusColumnId | null;
  readonly presenter?: boolean | null;
  /** When set with {@link architectureId}, rewrites flat peer review URLs onto the Working nested desk (AO-33). */
  readonly runId?: string | null;
  readonly architectureId?: string | null;
};

function isFlatPeerReviewPathForNestedRewrite(runId: string, architectureId: string): boolean {
  if (runId.length === 0 || architectureId.length === 0) {
    return false;
  }

  return window.location.pathname === reviewDetailPath(runId);
}

function applyFindingIdSearchMutation(
  params: URLSearchParams,
  findingId: string | null | undefined,
): void {
  if (findingId === undefined) {
    return;
  }

  if (findingId === null) {
    params.delete(REVIEW_DETAIL_FINDING_PARAM);
    params.delete(ARCHITECTURE_DIAGRAM_FINDING_PARAM);

    return;
  }

  const trimmed = findingId.trim();

  if (trimmed.length > 0) {
    params.set(REVIEW_DETAIL_FINDING_PARAM, trimmed);
    params.delete(ARCHITECTURE_DIAGRAM_FINDING_PARAM);

    return;
  }

  params.delete(REVIEW_DETAIL_FINDING_PARAM);
  params.delete(ARCHITECTURE_DIAGRAM_FINDING_PARAM);
}

function applyWorkbenchFocusSearchMutation(
  params: URLSearchParams,
  workbenchFocus: ReviewWorkbenchFocusColumnId | null | undefined,
): void {
  if (workbenchFocus === undefined) {
    return;
  }

  if (workbenchFocus === null) {
    params.delete(REVIEW_DETAIL_WORKBENCH_FOCUS_PARAM);

    return;
  }

  params.set(REVIEW_DETAIL_WORKBENCH_FOCUS_PARAM, workbenchFocus);
}

function applyPresenterSearchMutation(
  params: URLSearchParams,
  presenter: boolean | null | undefined,
): void {
  if (presenter === undefined) {
    return;
  }

  if (presenter === null) {
    params.delete("presenter");

    return;
  }

  if (presenter === true) {
    params.set("presenter", "1");
  }
}

function applyHashMutation(url: URL, hash: string | null | undefined): void {
  if (hash === undefined) {
    return;
  }

  if (hash === null) {
    url.hash = "";

    return;
  }

  const normalized = hash.replace(/^#/, "").trim();
  url.hash = normalized.length > 0 ? `#${normalized}` : "";
}

function applyReviewDetailTabUrlMutations(
  url: URL,
  tab: ReviewDetailTabId,
  options?: WriteReviewDetailTabToUrlOptions,
): void {
  url.searchParams.set(REVIEW_DETAIL_TAB_PARAM, tab);
  applyFindingIdSearchMutation(url.searchParams, options?.findingId);
  applyWorkbenchFocusSearchMutation(url.searchParams, options?.workbenchFocus);
  applyPresenterSearchMutation(url.searchParams, options?.presenter);
  applyHashMutation(url, options?.hash);
}

function commitReviewDetailLocationHref(nextHref: string, currentHref: string): void {
  if (nextHref === currentHref) {
    return;
  }

  window.history.replaceState(null, "", nextHref);
}

type ReviewDetailNestedDeskRewriteOptions = {
  readonly runId?: string | null;
  readonly architectureId?: string | null;
};

function commitReviewDetailHrefWithOptionalNestedDeskRewrite(
  url: URL,
  options?: ReviewDetailNestedDeskRewriteOptions,
): void {
  const trimmedRunId = options?.runId?.trim() ?? "";
  const trimmedArchitectureId = options?.architectureId?.trim() ?? "";

  if (isFlatPeerReviewPathForNestedRewrite(trimmedRunId, trimmedArchitectureId)) {
    commitReviewDetailLocationHref(
      `${resolveArchitectureReviewHref(trimmedRunId, trimmedArchitectureId)}${url.search}${url.hash}`,
      `${window.location.pathname}${window.location.search}${window.location.hash}`,
    );

    return;
  }

  commitReviewDetailLocationHref(url.toString(), window.location.href);
}

/** Updates `reviewTab` in the address bar without a Next.js soft navigation. */
export function writeReviewDetailTabToUrl(
  tab: ReviewDetailTabId,
  options?: WriteReviewDetailTabToUrlOptions,
): void {
  if (typeof window === "undefined") {
    return;
  }

  const url = new URL(window.location.href);
  applyReviewDetailTabUrlMutations(url, tab, options);

  // Nested-desk rewrites used to call buildReviewDetailTabHref, which constructs a
  // fresh query and dropped extra deep-link keys such as muteFindingId.
  commitReviewDetailHrefWithOptionalNestedDeskRewrite(url, options);
}

export type WriteReviewDetailFindingIdToUrlOptions = ReviewDetailNestedDeskRewriteOptions;

/** Mutates only `findingId` in the address bar (avoids stale tab/focus rewrites during selection sync). */
export function writeReviewDetailFindingIdToUrl(
  findingId: string | null,
  options?: WriteReviewDetailFindingIdToUrlOptions,
): void {
  if (typeof window === "undefined") {
    return;
  }

  const url = new URL(window.location.href);

  if (findingId === null) {
    url.searchParams.delete(REVIEW_DETAIL_FINDING_PARAM);
    url.searchParams.delete(ARCHITECTURE_DIAGRAM_FINDING_PARAM);
  } else {
    const trimmed = findingId.trim();

    if (trimmed.length > 0) {
      url.searchParams.set(REVIEW_DETAIL_FINDING_PARAM, trimmed);
      url.searchParams.delete(ARCHITECTURE_DIAGRAM_FINDING_PARAM);
    } else {
      url.searchParams.delete(REVIEW_DETAIL_FINDING_PARAM);
      url.searchParams.delete(ARCHITECTURE_DIAGRAM_FINDING_PARAM);
    }
  }

  const currentHref = `${window.location.pathname}${window.location.search}${window.location.hash}`;
  const nextHref = url.toString();

  if (nextHref === currentHref && !isFlatPeerReviewPathForNestedRewrite(
    options?.runId?.trim() ?? "",
    options?.architectureId?.trim() ?? "",
  )) {
    return;
  }

  commitReviewDetailHrefWithOptionalNestedDeskRewrite(url, options);
}

/** Reads the active review tab from the current browser location. */
export function readReviewDetailTabFromWindowLocation(): ReviewDetailTabId {
  if (typeof window === "undefined") {
    return REVIEW_DETAIL_DEFAULT_TAB;
  }

  const fromHash = resolveReviewDetailTabFromHash(window.location.hash.slice(1));

  if (fromHash !== null) {
    return fromHash;
  }

  return resolveReviewDetailTabFromLocation(
    new URLSearchParams(window.location.search).get(REVIEW_DETAIL_TAB_PARAM),
    new URLSearchParams(window.location.search).get("archTab"),
  );
}

export function readReviewDetailTabFromHref(href: string): ReviewDetailTabId | null {
  try {
    const url = new URL(href, "http://archlucid.local");
    const fromHash = resolveReviewDetailTabFromHash(url.hash.slice(1));

    if (fromHash !== null) {
      return fromHash;
    }

    const fromParam = url.searchParams.get(REVIEW_DETAIL_TAB_PARAM);
    const fromArch = url.searchParams.get("archTab");
    const hasArchTab =
      fromArch !== null
      && fromArch.trim().length > 0
      && (Object.keys(ARCH_TAB_TO_REVIEW_TAB) as readonly string[]).includes(fromArch);

    if (!isReviewDetailTabId(fromParam) && !hasArchTab) {
      return null;
    }

    return resolveReviewDetailTabFromLocation(fromParam, fromArch);
  } catch {
    return null;
  }
}
