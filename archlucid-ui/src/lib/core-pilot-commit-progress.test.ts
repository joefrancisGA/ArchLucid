import { describe, expect, it } from "vitest";

import {
  corePilotStepBadgeLabel,
  deriveCorePilotCommitProgressState,
} from "@/lib/core-pilot-commit-progress";

describe("core-pilot-commit-progress", () => {
  it("committed wins even when latestRunId is null", () => {
    expect(deriveCorePilotCommitProgressState(true, null)).toBe("committed");
    expect(corePilotStepBadgeLabel("committed", false)).toBe("Step 4 of 5 · Export");
  });

  it("has-run when not committed but a run exists", () => {
    expect(deriveCorePilotCommitProgressState(false, "run-1")).toBe("has-run");
    expect(corePilotStepBadgeLabel("has-run", false)).toBe("Step 2 of 5 · Execute");
  });

  it("no-run when no commit and no runs", () => {
    expect(deriveCorePilotCommitProgressState(false, null)).toBe("no-run");
    expect(corePilotStepBadgeLabel("no-run", false)).toBe("Step 1 of 5 · Intake");
  });
  it("distinguishes readiness to finalize from execution and recorded export from finalization", () => {
    expect(corePilotStepBadgeLabel("has-run", true)).toBe("Step 3 of 5 · Finalize");
    expect(corePilotStepBadgeLabel("committed", false, true)).toBe("Step 5 of 5 · Export-ready");
  });
});
