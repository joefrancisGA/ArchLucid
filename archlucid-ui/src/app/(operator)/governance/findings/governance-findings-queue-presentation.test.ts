import { describe, expect, it } from "vitest";

import { formatGovernanceFindingsQueueCountBreakdown } from "@/app/(operator)/governance/findings/governance-findings-queue-presentation";

const finding = (recordKind: "finding" | "decision") => ({ runId: "run", runLabel: "Review", manifestId: "", findingId: recordKind, title: "Record", severity: "High", category: "Security", status: "Open", recommended: "Review", recordKind });

describe("governance queue count breakdown", () => {
  it("separates findings and decisions and states filtering", () => {
    expect(formatGovernanceFindingsQueueCountBreakdown([finding("finding")], [finding("finding"), finding("decision")], true)).toBe("1 finding · 0 decisions shown of 1 finding + 1 decision · filtered view");
  });
});