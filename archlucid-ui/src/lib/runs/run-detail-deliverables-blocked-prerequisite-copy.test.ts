import { describe, expect, it } from "vitest";

import {
  RUN_DETAIL_DELIVERABLES_BLOCKED_PREREQUISITE_CAPTURE_LINE,
  RUN_DETAIL_DELIVERABLES_BLOCKED_PREREQUISITE_FINALIZE_LINE,
  RUN_DETAIL_DELIVERABLES_BLOCKED_PREREQUISITE_SEAL_LINE,
  deliverablesBlockedPrerequisiteLine,
  resolveDeliverablesBlockedPrerequisiteKind,
} from "@/lib/runs/run-detail-deliverables-blocked-prerequisite-copy";

describe("resolveDeliverablesBlockedPrerequisiteKind", () => {
  it("names capture before seal", () => {
    expect(
      resolveDeliverablesBlockedPrerequisiteKind({ captureIncomplete: true, packageSealed: false }),
    ).toBe("capture");
    expect(deliverablesBlockedPrerequisiteLine("capture")).toBe(
      RUN_DETAIL_DELIVERABLES_BLOCKED_PREREQUISITE_CAPTURE_LINE,
    );
  });

  it("names seal when capture is complete and the package is unsealed", () => {
    expect(
      resolveDeliverablesBlockedPrerequisiteKind({ captureIncomplete: false, packageSealed: false }),
    ).toBe("seal");
    expect(deliverablesBlockedPrerequisiteLine("seal")).toBe(
      RUN_DETAIL_DELIVERABLES_BLOCKED_PREREQUISITE_SEAL_LINE,
    );
  });

  it("names finalize when capture is complete and the package is sealed", () => {
    expect(
      resolveDeliverablesBlockedPrerequisiteKind({ captureIncomplete: false, packageSealed: true }),
    ).toBe("finalize");
    expect(deliverablesBlockedPrerequisiteLine("finalize")).toBe(
      RUN_DETAIL_DELIVERABLES_BLOCKED_PREREQUISITE_FINALIZE_LINE,
    );
  });
});
