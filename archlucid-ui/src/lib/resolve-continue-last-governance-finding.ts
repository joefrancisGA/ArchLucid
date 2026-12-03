import type { GovernanceFindingQueueRow } from "@/app/(operator)/governance/findings/governance-finding-queue-row";
import {
  type GovernanceFindingInspectHrefOptions,
  resolveGovernanceQueueAuxiliaryFindingHref,
} from "@/components/governance/findings/governance-findings-navigation";
import { normalizeGovernanceQueueFindingId } from "@/lib/governance/governance-findings-queue-selection";
import { asReadonlyArray } from "@/lib/continue-last-list-guard";
import { OPERATOR_RECENT_VIEWS_STORAGE_KEY, parseStoredRecentViews } from "@/lib/operator/operator-recent-views";

const REVIEW_FINDING_HREF_PATTERN = /^\/architecture\/reviews\/([^/]+)\/findings\/([^/]+)/i;

export type GovernanceFindingsContinueLastTarget = {
  readonly findingId: string;
  readonly title: string;
    readonly reviewLabel: string;
  readonly href: string;
};

export type ResolveContinueLastGovernanceFindingOptions = {
  /** When true, resume from recent views even if the queue returned zero rows (assigned-to-me zero state). */
  readonly allowRecentWithoutLoadedRow?: boolean;
  readonly inspectHrefOptions?: GovernanceFindingInspectHrefOptions;
  readonly findingsQueueRunId?: string | null;
};

function findingKeyFromRecentHref(href: string): { readonly runId: string; readonly findingId: string } | null {
  const path = href.split("?")[0] ?? "";
  const match = REVIEW_FINDING_HREF_PATTERN.exec(path);

  if (match === null) {
    return null;
  }

  try {
    const runId = decodeURIComponent(match[1] ?? "").trim();
    const findingId = decodeURIComponent(match[2] ?? "").trim();

    if (runId.length === 0 || findingId.length === 0) {
      return null;
    }

    return { runId, findingId };
  } catch (error) {
    if (error instanceof URIError) {
      return null;
    }

    throw error;
  }
}

function readRecentFindingKey(): { readonly runId: string; readonly findingId: string } | null {
  if (typeof window === "undefined") {
    return null;
  }

  try {
    const raw = window.localStorage.getItem(OPERATOR_RECENT_VIEWS_STORAGE_KEY);
    const state = parseStoredRecentViews(raw);

    for (const entry of state.entries) {
      const key = findingKeyFromRecentHref(entry.href);

      if (key !== null) {
        return key;
      }
    }
  } catch {
    return null;
  }

  return null;
}

function toTarget(
  row: GovernanceFindingQueueRow,
  findingsQueueRunId?: string | null,
  inspectHrefOptions?: GovernanceFindingInspectHrefOptions,
): GovernanceFindingsContinueLastTarget {
  const trimmedRunLabel = row.runLabel.trim();

  return {
    findingId: row.findingId,
    title: row.title,
    reviewLabel: trimmedRunLabel.length > 0 ? trimmedRunLabel : "Review label was not stored.",
    href: resolveGovernanceQueueAuxiliaryFindingHref(row.runId, row.findingId, {
      inspectHrefOptions,
      findingsQueueRunId,
    }),
  };
}

function resolveContinueLastFromRecentViewOnly(
  options?: ResolveContinueLastGovernanceFindingOptions,
): GovernanceFindingsContinueLastTarget | null {
  const recentKey = readRecentFindingKey();

  if (recentKey === null) {
    return null;
  }

  return {
    findingId: recentKey.findingId,
    title: "Last viewed finding",
    reviewLabel: "Recorded review",
    href: resolveGovernanceQueueAuxiliaryFindingHref(recentKey.runId, recentKey.findingId, {
      inspectHrefOptions: options?.inspectHrefOptions,
      findingsQueueRunId: options?.findingsQueueRunId,
    }),
  };
}

/** Resolves the finding to pin as Continue last viewed on the findings queue. */
export function resolveContinueLastGovernanceFinding(
  rows: unknown,
  findingsQueueRunId?: string | null,
  inspectHrefOptions?: GovernanceFindingInspectHrefOptions,
  options?: ResolveContinueLastGovernanceFindingOptions,
): GovernanceFindingsContinueLastTarget | null {
  const normalizedRows = asReadonlyArray<GovernanceFindingQueueRow>(rows);

  if (normalizedRows === null) {
    return null;
  }

  const findingRows = normalizedRows.filter(
    (row) =>
      row?.recordKind === "finding"
      && typeof row?.runId === "string"
      && typeof row?.findingId === "string"
      && typeof row?.title === "string"
      && row.runId.trim().length > 0
      && (row?.agingDays == null || typeof row.agingDays === "number"),
  );

  if (findingRows.length === 0) {
    if (options?.allowRecentWithoutLoadedRow === true) {
      return resolveContinueLastFromRecentViewOnly({
        allowRecentWithoutLoadedRow: true,
        inspectHrefOptions: options.inspectHrefOptions ?? inspectHrefOptions,
        findingsQueueRunId: options.findingsQueueRunId ?? findingsQueueRunId,
      });
    }

    return null;
  }

  const recentKey = readRecentFindingKey();

  if (recentKey !== null) {
    const recentMatch = findingRows.find(
      (row) =>
        row.runId.trim() === recentKey.runId
        && normalizeGovernanceQueueFindingId(row.findingId) === recentKey.findingId,
    );

    if (recentMatch !== undefined) {
      return toTarget(recentMatch, findingsQueueRunId, inspectHrefOptions);
    }

    const findingIdMatch = findingRows.find(
      (row) => normalizeGovernanceQueueFindingId(row.findingId) === recentKey.findingId,
    );

    if (findingIdMatch !== undefined) {
      return toTarget(findingIdMatch, findingsQueueRunId, inspectHrefOptions);
    }
  }

  const oldestOpen = findingRows
    .slice()
    .sort((left, right) => (right.agingDays ?? -1) - (left.agingDays ?? -1))[0];

  return oldestOpen === undefined ? null : toTarget(oldestOpen, findingsQueueRunId, inspectHrefOptions);
}
