import { describe, expect, it } from "vitest";

import {
  auditEventFriendlyTitle,
  auditEventLifecycleStage,
  ReviewAuditLifecycleStage,
} from "@/lib/audit-event-presentation";

describe("auditEventFriendlyTitle", () => {
  it("labels missing event type codes honestly", () => {
    expect(auditEventFriendlyTitle("")).toBe("Event type was not stored.");
    expect(auditEventFriendlyTitle("   ")).toBe("Event type was not stored.");
  });

  it("matches Contracts buyer titles for known audit spine codes", () => {
    expect(auditEventFriendlyTitle("RunStarted")).toBe("Review started");
    expect(auditEventFriendlyTitle("ManifestFinalized")).toBe("Review finalized");
    expect(auditEventFriendlyTitle("GovernanceApprovalRequested")).toBe("Approval requested");
    expect(auditEventFriendlyTitle("Workspace.ModelExecutionProfileUpdated")).toBe(
      "Workspace model execution profile updated",
    );
    expect(auditEventFriendlyTitle("Run.ModelExecutionProfileOverrideApplied")).toBe(
      "Review model execution profile override applied",
    );
    expect(auditEventFriendlyTitle("ManifestViewed")).toBe("Review viewed");
    expect(auditEventFriendlyTitle("com.example.seat-released")).toBe(
      "Event type has no reviewer label: com.example.seat-released",
    );
  });
});

describe("auditEventLifecycleStage", () => {
  it("distinguishes record activity from finalization", () => {
    expect(auditEventLifecycleStage("ManifestGenerated")).toBe(ReviewAuditLifecycleStage.ManifestActivity);
    expect(auditEventLifecycleStage("ManifestViewed")).toBe(ReviewAuditLifecycleStage.ManifestActivity);
    expect(auditEventLifecycleStage("ManifestFinalized")).toBe(ReviewAuditLifecycleStage.ManifestFinalized);
  });

  it("matches Contracts coarse buckets", () => {
    expect(auditEventLifecycleStage("RunSubmitted")).toBe(ReviewAuditLifecycleStage.ReviewStarted);
    expect(auditEventLifecycleStage("FindingsSnapshotSealed")).toBe(ReviewAuditLifecycleStage.FindingsCaptured);
    expect(auditEventLifecycleStage("GovernanceApprovalRequested")).toBe(ReviewAuditLifecycleStage.GovernanceHandoff);
  });
});
