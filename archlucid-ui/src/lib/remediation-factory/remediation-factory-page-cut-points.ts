import type {
  SecurityEvidencePathCutPoint,
  SecurityEvidencePathRankedPage,
  SecurityEvidencePathRankSummary,
} from "@/lib/security-evidence-path-types";

const PAGE_CUT_LIMIT = 10;

export type RemediationFactoryRankedPageCutOptions = {
  readonly omitSnapshotTopCutPointsFallback?: boolean;
};

export function remediationFactoryCutsForRankedPage(
  page: Pick<SecurityEvidencePathRankedPage, "items" | "topCutPoints"> | null | undefined,
  options?: RemediationFactoryRankedPageCutOptions,
): readonly SecurityEvidencePathCutPoint[] {
  if (page == null) {
    return [];
  }

  const fromPage = cutsCitedByRankedPage(page.items);

  // The factory ranked query does not send a snapshot id, so topCutPoints stays empty.
  if (fromPage.length > 0) {
    return fromPage;
  }

  if (options?.omitSnapshotTopCutPointsFallback === true) {
    return [];
  }

  return cutsCitedByRankedPage(
    page.topCutPoints.map((cut) => ({ relatedCutPoints: [cut] })),
  );
}

function cutsCitedByRankedPage(
  items: ReadonlyArray<Pick<SecurityEvidencePathRankSummary, "relatedCutPoints">>,
): SecurityEvidencePathCutPoint[] {
  const byId = new Map<string, SecurityEvidencePathCutPoint>();

  for (const item of items) {

    for (const cut of item.relatedCutPoints) {
      const cutPointKey = cutPointAggregationKey(cut.cutPointId);

      if (cutPointKey.length === 0) {
        continue;
      }

      const prior = byId.get(cutPointKey);

      if (prior === undefined) {
        byId.set(cutPointKey, normalizeCutPointCollapsedPathIds(cut));
      } else {
        byId.set(cutPointKey, retainRicherCutPoint(prior, cut));
      }
    }
  }

  return [...byId.values()].sort(comparePageCuts).slice(0, PAGE_CUT_LIMIT);
}

function cutPointAggregationKey(cutPointId: string): string {
  return cutPointId.trim();
}

function normalizeCutPointCollapsedPathIds(
  cut: SecurityEvidencePathCutPoint,
): SecurityEvidencePathCutPoint {
  return combineCutPointCollapsedPaths(cut, {
    ...cut,
    collapsedPathIds: [],
    pathsCollapsedCount: null,
  });
}

function retainRicherCutPoint(
  existing: SecurityEvidencePathCutPoint,
  candidate: SecurityEvidencePathCutPoint,
): SecurityEvidencePathCutPoint {
  const preferred = pickPreferredCutPointPayload(existing, candidate);
  const secondary = preferred === existing ? candidate : existing;

  return combineCutPointCollapsedPaths(preferred, secondary);
}

function pickPreferredCutPointPayload(
  existing: SecurityEvidencePathCutPoint,
  candidate: SecurityEvidencePathCutPoint,
): SecurityEvidencePathCutPoint {
  const leverage = compareOptionalNumberDescending(existing.leverageScore, candidate.leverageScore);

  if (leverage > 0) {
    return candidate;
  }

  if (leverage < 0) {
    return existing;
  }

  const order = compareOptionalNumberAscending(existing.cutOrder, candidate.cutOrder);

  if (order > 0) {
    return candidate;
  }

  if (order < 0) {
    return existing;
  }

  return existing;
}

function combineCutPointCollapsedPaths(
  primary: SecurityEvidencePathCutPoint,
  secondary: SecurityEvidencePathCutPoint,
): SecurityEvidencePathCutPoint {
  const seen = new Set<string>();
  const mergedPathIds: string[] = [];

  for (const pathId of [...primary.collapsedPathIds, ...secondary.collapsedPathIds]) {
    const trimmed = pathId.trim();

    if (trimmed.length === 0 || seen.has(trimmed)) {
      continue;
    }

    seen.add(trimmed);
    mergedPathIds.push(trimmed);
  }

  const storedCount = maxFiniteNumber(primary.pathsCollapsedCount, secondary.pathsCollapsedCount);
  const pathsCollapsedCount =
    storedCount !== null
      ? Math.max(storedCount, mergedPathIds.length)
      : mergedPathIds.length > 0
        ? mergedPathIds.length
        : null;

  const normalizedCutPointId = cutPointAggregationKey(primary.cutPointId);

  return {
    ...primary,
    cutPointId: normalizedCutPointId.length > 0 ? normalizedCutPointId : primary.cutPointId,
    collapsedPathIds: mergedPathIds,
    pathsCollapsedCount,
  };
}

function maxFiniteNumber(left: number | null, right: number | null): number | null {
  const values: number[] = [];

  if (left !== null && Number.isFinite(left)) {
    values.push(left);
  }

  if (right !== null && Number.isFinite(right)) {
    values.push(right);
  }

  if (values.length === 0) {
    return null;
  }

  return Math.max(...values);
}

function comparePageCuts(
  left: SecurityEvidencePathCutPoint,
  right: SecurityEvidencePathCutPoint,
): number {
  const leverage = compareOptionalNumberDescending(left.leverageScore, right.leverageScore);

  if (leverage !== 0) {
    return leverage;
  }

  const order = compareOptionalNumberAscending(left.cutOrder, right.cutOrder);

  if (order !== 0) {
    return order;
  }

  return left.cutPointId.localeCompare(right.cutPointId);
}

function compareOptionalNumberDescending(left: number | null, right: number | null): number {
  return missingAsLowest(right) - missingAsLowest(left);
}

function compareOptionalNumberAscending(left: number | null, right: number | null): number {
  return missingAsHighest(left) - missingAsHighest(right);
}

function missingAsLowest(value: number | null): number {
  if (value === null || !Number.isFinite(value)) {
    return Number.NEGATIVE_INFINITY;
  }

  return value;
}

function missingAsHighest(value: number | null): number {
  if (value === null || !Number.isFinite(value)) {
    return Number.POSITIVE_INFINITY;
  }

  return value;
}
