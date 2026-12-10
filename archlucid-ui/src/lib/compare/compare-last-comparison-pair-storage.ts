import { operatorScopedLocalStorageKey } from "@/lib/operator/operator-scoped-local-storage-key";

export const COMPARE_LAST_COMPARISON_PAIR_STORAGE_KEY_PREFIX =
  "archlucid_compare_continue_last_pair_v1:" as const;

/** Legacy global key — do not read after scope-aware storage shipped. */
export const COMPARE_LAST_COMPARISON_PAIR_STORAGE_KEY = "archlucid_compare_continue_last_pair_v1" as const;

export type CompareLastComparisonPair = {
  readonly priorRunId: string;
  readonly laterRunId: string;
};

function compareLastComparisonPairStorageKey(): string {
  return operatorScopedLocalStorageKey(COMPARE_LAST_COMPARISON_PAIR_STORAGE_KEY_PREFIX);
}

function parseCompareLastComparisonPair(raw: string): CompareLastComparisonPair | null {
  const parsed = JSON.parse(raw) as CompareLastComparisonPair;
  const priorRunId = parsed?.priorRunId?.trim() ?? "";
  const laterRunId = parsed?.laterRunId?.trim() ?? "";

  if (priorRunId.length === 0 || laterRunId.length === 0) {
    return null;
  }

  return { priorRunId, laterRunId };
}

export function readCompareLastComparisonPair(): CompareLastComparisonPair | null {
  if (typeof window === "undefined") {
    return null;
  }

  try {
    const scopedRaw = window.localStorage.getItem(compareLastComparisonPairStorageKey());

    if (scopedRaw !== null && scopedRaw.trim().length > 0) {
      return parseCompareLastComparisonPair(scopedRaw);
    }

    const legacyRaw = window.localStorage.getItem(COMPARE_LAST_COMPARISON_PAIR_STORAGE_KEY);

    if (legacyRaw === null || legacyRaw.trim().length === 0) {
      return null;
    }

    const pair = parseCompareLastComparisonPair(legacyRaw);

    if (pair === null) {
      return null;
    }

    window.localStorage.setItem(compareLastComparisonPairStorageKey(), legacyRaw);
    window.localStorage.removeItem(COMPARE_LAST_COMPARISON_PAIR_STORAGE_KEY);

    return pair;
  } catch {
    return null;
  }
}

export function writeCompareLastComparisonPair(pair: CompareLastComparisonPair): void {
  const priorRunId = pair.priorRunId.trim();
  const laterRunId = pair.laterRunId.trim();

  if (priorRunId.length === 0 || laterRunId.length === 0) {
    return;
  }

  try {
    window.localStorage.setItem(
      compareLastComparisonPairStorageKey(),
      JSON.stringify({ priorRunId, laterRunId }),
    );
    window.localStorage.removeItem(COMPARE_LAST_COMPARISON_PAIR_STORAGE_KEY);
  } catch {
    /* ignore */
  }
}