import { describe, expect, it } from "vitest";

import { REMEDIATION_FACTORY_PRIORITY_QUEUE_EMPTY_PARTIAL_CAPTURE_LINE } from "@/lib/remediation-factory/remediation-factory-priority-queue-empty-partial-capture-copy";
import { REMEDIATION_FACTORY_PRIORITY_QUEUE_LOAD_FAILURE_PARTIAL_CAPTURE_LINE } from "@/lib/remediation-factory/remediation-factory-priority-queue-load-failure-partial-capture-copy";
import { REMEDIATION_FACTORY_PRIORITY_QUEUE_PARTIAL_RANK_LINE } from "@/lib/remediation-factory/remediation-factory-priority-queue-partial-rank-copy";

describe("priority queue partial capture workspace", () => {
  it("calls the empty, unread, and partial queue a workspace list", () => {
    expect(REMEDIATION_FACTORY_PRIORITY_QUEUE_EMPTY_PARTIAL_CAPTURE_LINE).toBe(
      "An empty priority queue is not proof this workspace has no ranked findings when inventory capture completed with gaps.",
    );
    expect(REMEDIATION_FACTORY_PRIORITY_QUEUE_LOAD_FAILURE_PARTIAL_CAPTURE_LINE).toBe(
      "Priority queue could not be read; that is not proof this workspace has no ranked findings when inventory capture completed with gaps.",
    );
    expect(REMEDIATION_FACTORY_PRIORITY_QUEUE_PARTIAL_RANK_LINE).toBe(
      "Queue rank in this workspace does not backfill SecureNow Reader scope — partial capture may hide findings until recovery succeeds.",
    );
    expect(REMEDIATION_FACTORY_PRIORITY_QUEUE_EMPTY_PARTIAL_CAPTURE_LINE).not.toMatch(/snapshot/i);
    expect(REMEDIATION_FACTORY_PRIORITY_QUEUE_LOAD_FAILURE_PARTIAL_CAPTURE_LINE).not.toMatch(/snapshot/i);
    expect(REMEDIATION_FACTORY_PRIORITY_QUEUE_PARTIAL_RANK_LINE).not.toMatch(/snapshot/i);
  });
});
