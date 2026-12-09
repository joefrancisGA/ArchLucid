import { describe, expect, it } from "vitest";

import type { ApiLoadFailureState } from "@/lib/api-load-failure";
import { exportSealedManifestConflictMessage } from "@/lib/api/export-sealed-manifest-conflict";
import {
  COMPARE_BASELINE_RUN_STORAGE_KEY,
  COMPARE_BASELINE_RUN_STORAGE_KEY_PREFIX,
  persistCompareBaselineRunId,
  readCompareBaselineRunId,
} from "@/lib/compare-baseline-run";
import { consultingDocxMutationBlockedReason } from "@/lib/compare/consulting-docx-mutation-blocked-reason";
import {
  COMPARE_LAST_COMPARISON_PAIR_STORAGE_KEY,
  COMPARE_LAST_COMPARISON_PAIR_STORAGE_KEY_PREFIX,
  readCompareLastComparisonPair,
  writeCompareLastComparisonPair,
} from "@/lib/compare/compare-last-comparison-pair-storage";
import { writeOperatorScopeToStorage } from "@/lib/operator/operator-scope-storage";

function emptyDetail409(): ApiLoadFailureState {
  return {
    httpStatus: 409,
    message: "",
    problem: { detail: "   " },
    correlationId: null,
    retryAfterSeconds: null,
  };
}

describe("ASPECTS-FE-D-48790-compare-baseline-localstorage-missing-scope-key", () => {
  it("does not surface another scope baseline after operator scope switch", () => {
    try {
      writeOperatorScopeToStorage({
        tenantId: "11111111-1111-1111-1111-111111111111",
        workspaceId: "22222222-2222-2222-2222-222222222222",
        projectId: "33333333-3333-3333-3333-333333333333",
        workspaceLabel: "",
        projectLabel: "",
      });
      persistCompareBaselineRunId("foreign-baseline");

      writeOperatorScopeToStorage({
        tenantId: "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
        workspaceId: "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
        projectId: "cccccccc-cccc-cccc-cccc-cccccccccccc",
        workspaceLabel: "",
        projectLabel: "",
      });

      expect(readCompareBaselineRunId()).toBeNull();
    } finally {
      for (const key of Object.keys(window.localStorage)) {
        if (
          key.startsWith(COMPARE_BASELINE_RUN_STORAGE_KEY_PREFIX)
          || key === COMPARE_BASELINE_RUN_STORAGE_KEY
          || key === "archlucid_operator_scope_v1"
        ) {
          window.localStorage.removeItem(key);
        }
      }
    }
  });
});

describe("ASPECTS-FE-D-48810-compare-last-pair-localstorage-missing-scope-key", () => {
  it("isolates continue-last comparison pair per operator scope", () => {
    try {
      writeOperatorScopeToStorage({
        tenantId: "11111111-1111-1111-1111-111111111111",
        workspaceId: "22222222-2222-2222-2222-222222222222",
        projectId: "33333333-3333-3333-3333-333333333333",
        workspaceLabel: "",
        projectLabel: "",
      });
      writeCompareLastComparisonPair({ priorRunId: "prior-a", laterRunId: "later-a" });

      writeOperatorScopeToStorage({
        tenantId: "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
        workspaceId: "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
        projectId: "cccccccc-cccc-cccc-cccc-cccccccccccc",
        workspaceLabel: "",
        projectLabel: "",
      });

      expect(readCompareLastComparisonPair()).toBeNull();
    } finally {
      for (const key of Object.keys(window.localStorage)) {
        if (
          key.startsWith(COMPARE_LAST_COMPARISON_PAIR_STORAGE_KEY_PREFIX)
          || key === COMPARE_LAST_COMPARISON_PAIR_STORAGE_KEY
          || key === "archlucid_operator_scope_v1"
        ) {
          window.localStorage.removeItem(key);
        }
      }
    }
  });
});

describe("ASPECTS-FE-D-48825-consulting-docx-empty-409-compare-copy", () => {
  it("returns null for empty-detail 409 so export fallback copy can run", () => {
    expect(consultingDocxMutationBlockedReason(emptyDetail409())).toBeNull();
    expect(exportSealedManifestConflictMessage(emptyDetail409())).toContain("Export blocked");
  });
});