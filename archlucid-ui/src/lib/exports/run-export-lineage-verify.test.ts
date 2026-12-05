import { describe, expect, it } from "vitest";

import { exportVerifyBlockedRecovery } from "@/lib/exports/export-verify-recovery-copy";
import {
  formatRunExportLineageStatusLabel,
  isRunExportLineageAttested,
  type RunExportLineageVerificationResult,
} from "@/lib/exports/run-export-lineage-verify";

describe("run-export-lineage-verify (DR-10)", () => {
  it("treats Match as attested", () => {
    const result: RunExportLineageVerificationResult = {
      status: "Match",
      runId: "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
    };

    expect(isRunExportLineageAttested(result)).toBe(true);
    expect(formatRunExportLineageStatusLabel(result)).toBe("Integrity check passed");
  });

  it("labels omitted verify status as not stored (P-03)", () => {
    const omitted: RunExportLineageVerificationResult = {
      status: "StatusNotStored",
      runId: "eeeeeeeeeeeeeeeeeeeeeeeeeeeeeeee",
    };

    expect(formatRunExportLineageStatusLabel(omitted)).toBe("Export lineage status was not stored.");
  });

  it("labels NotAttested separately from hash mismatch (P-03)", () => {
    const notAttested: RunExportLineageVerificationResult = {
      status: "NotAttested",
      runId: "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
      detail: "No ManifestGenerated audit anchor found for this run.",
    };

    expect(isRunExportLineageAttested(notAttested)).toBe(false);
    expect(formatRunExportLineageStatusLabel(notAttested)).toBe("Export lineage was not attested.");

    const mismatch: RunExportLineageVerificationResult = {
      status: "Mismatch",
      runId: "cccccccccccccccccccccccccccccccc",
    };

    expect(isRunExportLineageAttested(mismatch)).toBe(false);
    expect(formatRunExportLineageStatusLabel(mismatch)).toBe("Integrity check failed");
  });

  it("does not report a hash mismatch when the verification status was not stored", () => {
    const omitted: RunExportLineageVerificationResult = {
      status: "StatusNotStored",
      runId: "eeeeeeeeeeeeeeeeeeeeeeeeeeeeeeee",
      detail: "Retry verification from the export menu.",
    };

    expect(isRunExportLineageAttested(omitted)).toBe(false);
    const recovery = exportVerifyBlockedRecovery(omitted);
    expect(recovery.whatFailed).toBe("Export lineage status was not stored. Retry verification from the export menu.");
    expect(recovery.whatIsIntact).toContain("no export file was downloaded");
  });

  it("continues to report a confirmed mismatch as a hash mismatch", () => {
    const recovery = exportVerifyBlockedRecovery({
      status: "Mismatch",
      runId: "cccccccccccccccccccccccccccccccc",
    });

    expect(recovery.whatFailed).toContain("hash mismatch");
  });

  it("builds TB-2155 recovery copy for blocked verify", () => {
    const recovery = exportVerifyBlockedRecovery({
      status: "NotAttested",
      runId: "dddddddddddddddddddddddddddddddd",
      detail: "Sealed manifest hash is missing on the committed golden manifest.",
    });

    expect(recovery.whatFailed).toContain("not attested");
    expect(recovery.whatIsIntact).toContain("no export file was downloaded");
    expect(recovery.nextStep).toContain("narrower export");
  });
});
