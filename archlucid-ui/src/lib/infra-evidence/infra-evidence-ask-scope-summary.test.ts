import { afterEach, describe, expect, it, vi } from "vitest";

import {
  formatInfraEvidenceAskScopeStack,
  resolveInfraEvidenceAskSnapshotFreshness,
} from "@/lib/infra-evidence/infra-evidence-ask-scope-summary";

describe("formatInfraEvidenceAskScopeStack", () => {
  it("formats a layered scope stack for Ask grounding", () => {
    expect(
      formatInfraEvidenceAskScopeStack({
        cloudResourceId: "11111111-1111-1111-1111-111111111111",
        snapshotId: "22222222-2222-2222-2222-222222222222",
        diffId: "diff-1",
        assessmentId: "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
        auditEvidenceSnapshotId: "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
        controlId: "cccccccc-cccc-cccc-cccc-cccccccccccc",
      }),
    ).toBe(
      "Resource name was not stored. Resource id: 11111111-1111-1111-1111-111111111111. → snapshot 22222222-2222-2222-2222-222222222222 (captured time was not stored) → Subscription was not stored. → drift diff diff-1 → audit control cccccccc-cccc-cccc-cccc-cccccccccccc",
    );
  });

  it("includes snapshot capture time in the scope stack when known", () => {
    const summary = formatInfraEvidenceAskScopeStack({
      cloudResourceId: "11111111-1111-1111-1111-111111111111",
      snapshotId: "22222222-2222-2222-2222-222222222222",
      snapshotCapturedUtc: "2026-09-08T22:44:27Z",
    });

    expect(summary).toContain("snapshot 22222222-2222-2222-2222-222222222222");
    expect(summary).toContain("captured");
  });

  it("states when snapshot capture time was not stored", () => {
    expect(formatInfraEvidenceAskScopeStack({
      snapshotId: "22222222-2222-2222-2222-222222222222",
      snapshotCapturedUtc: "",
    })).toBe(
      "snapshot 22222222-2222-2222-2222-222222222222 (captured time was not stored) → Subscription was not stored.",
    );
  });
});

describe("resolveInfraEvidenceAskSnapshotFreshness", () => {
  afterEach(() => {
    vi.unstubAllEnvs();
  });

  it("marks old snapshots as stale", () => {
    const freshness = resolveInfraEvidenceAskSnapshotFreshness(
      "22222222-2222-2222-2222-222222222222",
      "2020-01-01T00:00:00Z",
      Date.parse("2026-09-10T00:00:00Z"),
    );

    expect(freshness?.statusKind).toBe("needs-attention");
    expect(freshness?.statusLabel).toBe("Stale snapshot");
    expect(freshness?.snapshotId).toBe("22222222-2222-2222-2222-222222222222");
  });

  it("uses UTC when a snapshot capture reaches the stale threshold without an offset", () => {
    vi.stubEnv("TZ", "America/Los_Angeles");
    const freshness = resolveInfraEvidenceAskSnapshotFreshness(
      "snapshot-id",
      "2026-09-01T12:00:00",
      Date.parse("2026-09-08T12:00:00Z"),
    );

    expect(freshness?.statusLabel).toBe("Stale snapshot");
  });

  it("needs attention for a snapshot whose capture time is in the future", () => {
    const nowMs = Date.parse("2026-09-10T00:00:00Z");
    const freshness = resolveInfraEvidenceAskSnapshotFreshness("snapshot-id", "2026-09-11T00:00:00Z", nowMs);

    expect(freshness?.statusKind).toBe("needs-attention");
    expect(freshness?.statusLabel).toBe("Future-dated snapshot");
  });

  it("still marks a snapshot captured at the current time as current", () => {
    const now = "2026-09-10T00:00:00Z";
    const freshness = resolveInfraEvidenceAskSnapshotFreshness("snapshot-id", now, Date.parse(now));

    expect(freshness?.statusKind).toBe("ready");
    expect(freshness?.statusLabel).toBe("Current snapshot");
  });

  it("reports unknown freshness when a capture time cannot be read", () => {
    const freshness = resolveInfraEvidenceAskSnapshotFreshness("snapshot-id", "invalid-timestamp");

    expect(freshness?.statusKind).toBe("needs-attention");
    expect(freshness?.statusLabel).toBe("Snapshot freshness was not stored.");
  });

  it("marks snapshots without a capture time as having unknown freshness", () => {
    const freshness = resolveInfraEvidenceAskSnapshotFreshness(
      "22222222-2222-2222-2222-222222222222",
      "",
    );

    expect(freshness?.statusKind).toBe("needs-attention");
    expect(freshness?.statusLabel).toBe("Snapshot freshness was not stored.");
  });
});
