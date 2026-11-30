import type {
  SecurityEvidencePathCutPoint,
  SecurityEvidencePathRankedPage,
  SecurityEvidencePathRankSummary,
} from "@/lib/security-evidence-path-types";

const PAGE_CUT_LIMIT = 10;

export function remediationFactoryCutsForRankedPage(
  page: Pick<SecurityEvidencePathRankedPage, "items" | "topCutPoints"> | null | undefined,
): readonly SecurityEvidencePathCutPoint[] {
  if (page == null) {
    return [];
  }

  const fromPage = cutsCitedByRankedPage(page.items);

  // The factory ranked query does not send a snapshot id, so topCutPoints stays empty.
  if (fromPage.length > 0) {
    return fromPage;
  }

  return page.topCutPoints;
}

function cutsCitedByRankedPage(
  items: ReadonlyArray<Pick<SecurityEvidencePathRankSummary, "relatedCutPoints">>,
): SecurityEvidencePathCutPoint[] {
  const byId = new Map<string, SecurityEvidencePathCutPoint>();

  for (const item of items) {

    for (const cut of item.relatedCutPoints) {

      if (!byId.has(cut.cutPointId)) {
        byId.set(cut.cutPointId, cut);
      }
    }
  }

  return [...byId.values()].sort(comparePageCuts).slice(0, PAGE_CUT_LIMIT);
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
