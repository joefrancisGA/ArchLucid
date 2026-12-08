import { describe, expect, it } from "vitest";

import { askBlockedReason } from "@/lib/ask/ask-blocked-reason";
import { askRunCoverageHonestyBlockedReason } from "@/lib/ask/ask-run-coverage-honesty-blocked-reason";
import { auditExportBlockedReason } from "@/lib/audit/audit-export-blocked-reason";
import { exportSealedManifestConflictMessage } from "@/lib/api/export-sealed-manifest-conflict";
import type { ApiLoadFailureState } from "@/lib/api-load-failure";

function emptyDetail409(): ApiLoadFailureState {
  return {
    httpStatus: 409,
    message: "",
    problem: { detail: "   " },
    correlationId: null,
    retryAfterSeconds: null,
  };
}

describe("ASPECTS-FE-D-48533-ask-blocked-empty-409-compare-copy", () => {
  it("returns null for empty-detail 409", () => {
    expect(askBlockedReason(emptyDetail409())).toBeNull();
    expect(exportSealedManifestConflictMessage(emptyDetail409())).toContain("Export blocked");
  });
});

describe("ASPECTS-FE-D-48536-ask-coverage-honesty-empty-409-compare-copy", () => {
  it("returns null for empty-detail 409", () => {
    expect(askRunCoverageHonestyBlockedReason(emptyDetail409())).toBeNull();
  });
});

describe("ASPECTS-FE-D-48551-audit-export-empty-409-compare-copy", () => {
  it("returns null for empty-detail 409", () => {
    expect(auditExportBlockedReason(emptyDetail409())).toBeNull();
  });
});