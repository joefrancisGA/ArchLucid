import { describe, expect, it } from "vitest";

import {
  REMEDIATION_FACTORY_FINDINGS_AUDIENCE_LINE,
  remediationFactoryPriorityQueueFocusLine,
} from "@/lib/remediation-factory/remediation-factory-priority-queue-audience";

describe("remediation factory priority queue audience", () => {
  it("calls the queue workspace open findings, not the current inventory snapshot", () => {
    expect(REMEDIATION_FACTORY_FINDINGS_AUDIENCE_LINE).toBe(
      "These are SecureNow findings with open status in this workspace. Recurred findings are counted as open and are not listed here.",
    );
    expect(REMEDIATION_FACTORY_FINDINGS_AUDIENCE_LINE).not.toMatch(/inventory snapshot/i);
  });

  it("counts the focused queue as workspace open findings", () => {
    expect(remediationFactoryPriorityQueueFocusLine(1)).toBe(
      "Priority queue: 1 finding with open status in this workspace. Step focus is on the selected path below.",
    );
    expect(remediationFactoryPriorityQueueFocusLine(2)).toBe(
      "Priority queue: 2 findings with open status in this workspace. Step focus is on the selected path below.",
    );
  });
});
