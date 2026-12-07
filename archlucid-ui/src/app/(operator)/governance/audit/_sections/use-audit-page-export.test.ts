import { describe, expect, it } from "vitest";

import {
  resolveAuditPageCsvExportUiAllowed,
  resolveAuditPageExportCareerContext,
} from "./use-audit-page-export";
import { StructuralExecutionModeWire } from "@/lib/structural-execution-mode";

describe("resolveAuditPageCsvExportUiAllowed", () => {
  const readyBase = {
    exportDateRangeReady: true,
    exportRoleOk: true,
    scopedRunId: "run-1",
  };

  it("blocks Working desk scoped export until run summary query settles", () => {
    expect(
      resolveAuditPageCsvExportUiAllowed({
        ...readyBase,
        workingDesk: true,
        runSummaryQuerySuccess: false,
        runSummaryQueryError: false,
      }),
    ).toBe(false);

    expect(
      resolveAuditPageCsvExportUiAllowed({
        ...readyBase,
        workingDesk: true,
        runSummaryQuerySuccess: true,
        runSummaryQueryError: false,
      }),
    ).toBe(true);

    expect(
      resolveAuditPageCsvExportUiAllowed({
        ...readyBase,
        workingDesk: true,
        runSummaryQuerySuccess: false,
        runSummaryQueryError: true,
      }),
    ).toBe(true);
  });

  it("does not wait on run summary when not on Working desk or run is unscoped", () => {
    expect(
      resolveAuditPageCsvExportUiAllowed({
        ...readyBase,
        workingDesk: false,
        runSummaryQuerySuccess: false,
        runSummaryQueryError: false,
      }),
    ).toBe(true);

    expect(
      resolveAuditPageCsvExportUiAllowed({
        ...readyBase,
        workingDesk: true,
        scopedRunId: "",
        runSummaryQuerySuccess: false,
        runSummaryQueryError: false,
      }),
    ).toBe(true);
  });
});

describe("resolveAuditPageExportCareerContext", () => {
  it("returns null posture when runId filter is empty", () => {
    expect(
      resolveAuditPageExportCareerContext({
        runId: "",
        progressSummary: null,
        liveDoor: "career",
        workingDesk: true,
      }),
    ).toEqual({ auditExportPosture: null, blockedReason: null });
  });

  it("stamps posture when runId filter is set", () => {
    const result = resolveAuditPageExportCareerContext({
      runId: "run-1",
      progressSummary: {
        runId: "run-1",
        structuralExecutionMode: StructuralExecutionModeWire.Simulator,
        workingCareerRehearsalDoor: "rehearsal",
      },
      liveDoor: "rehearsal",
      workingDesk: false,
    });

    expect(result.blockedReason).toBeNull();
    expect(result.auditExportPosture).toEqual({
      structuralExecutionMode: StructuralExecutionModeWire.Simulator,
      workingCareerRehearsalDoor: "rehearsal",
      rehearsalIncomplete: true,
    });
  });

  it("blocks Working career simulator audit export when runId filter is set", () => {
    const result = resolveAuditPageExportCareerContext({
      runId: "run-1",
      progressSummary: {
        runId: "run-1",
        structuralExecutionMode: StructuralExecutionModeWire.Simulator,
        workingCareerRehearsalDoor: "career",
      },
      liveDoor: "career",
      workingDesk: true,
    });

    expect(result.auditExportPosture).toBeNull();
    expect(result.blockedReason).not.toBeNull();
  });
});
