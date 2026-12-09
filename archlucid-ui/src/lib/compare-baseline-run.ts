import type { RunSummary } from "@/types/authority";

import { operatorScopedLocalStorageKey } from "@/lib/operator/operator-scoped-local-storage-key";

/** Browser localStorage prefix for the operator-chosen compare baseline run id. */
export const COMPARE_BASELINE_RUN_STORAGE_KEY_PREFIX = "archlucid_compare_baseline_run_id_v1:" as const;

/** Legacy global key — do not read after scope-aware storage shipped. */
export const COMPARE_BASELINE_RUN_STORAGE_KEY = "archlucid_compare_baseline_run_id_v1" as const;

/** Same-tab notification when baseline changes ({@link persistCompareBaselineRunId}). */
export const COMPARE_BASELINE_CHANGED_EVENT = "archlucid:compare-baseline-changed";

function compareBaselineRunStorageKey(): string {
  return operatorScopedLocalStorageKey(COMPARE_BASELINE_RUN_STORAGE_KEY_PREFIX);
}

export function isCompareBaselineRunStorageEventKey(storageKey: string | null): boolean {
  if (storageKey === null) {
    return false;
  }

  return (
    storageKey === COMPARE_BASELINE_RUN_STORAGE_KEY
    || storageKey.startsWith(COMPARE_BASELINE_RUN_STORAGE_KEY_PREFIX)
  );
}

/** True when the run has a committed golden manifest suitable as a compare anchor. */
export function isRunCommittedForBaseline(run: RunSummary): boolean {
  return run.hasGoldenManifest === true;
}

export function readCompareBaselineRunId(): string | null {
  if (typeof window === "undefined") {
    return null;
  }

  try {
    const scopedRaw = window.localStorage.getItem(compareBaselineRunStorageKey())?.trim() ?? "";

    if (scopedRaw.length > 0) {
      return scopedRaw;
    }

    const legacyRaw = window.localStorage.getItem(COMPARE_BASELINE_RUN_STORAGE_KEY)?.trim() ?? "";

    if (legacyRaw.length === 0) {
      return null;
    }

    window.localStorage.setItem(compareBaselineRunStorageKey(), legacyRaw);
    window.localStorage.removeItem(COMPARE_BASELINE_RUN_STORAGE_KEY);

    return legacyRaw;
  } catch {
    return null;
  }
}

export function persistCompareBaselineRunId(runId: string): void {
  const id = runId.trim();

  if (id.length === 0 || typeof window === "undefined") {
    return;
  }

  try {
    window.localStorage.setItem(compareBaselineRunStorageKey(), id);
    window.localStorage.removeItem(COMPARE_BASELINE_RUN_STORAGE_KEY);
    window.dispatchEvent(new Event(COMPARE_BASELINE_CHANGED_EVENT));
  } catch {
    /* ignore quota / private mode */
  }
}