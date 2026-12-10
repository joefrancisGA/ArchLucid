import { describe, expect, it } from "vitest";

import {
  auditEvidenceSealedManifestConflictMessage,
  formatAuditEvidenceSealedManifestAwareApiError,
} from "./audit-evidence-sealed-manifest-conflict";

describe("auditEvidenceSealedManifestConflictMessage", () => {
  it("returns problem detail for HTTP 409 failures", () => {
    const message = auditEvidenceSealedManifestConflictMessage({
      message: "Conflict",
      problem: { detail: "Sealed manifest hash verification failed." },
      correlationId: null,
      httpStatus: 409,
      retryAfterSeconds: null,
    });

    expect(message).toBe("Sealed manifest hash verification failed.");
  });

  it("falls back to default copy for 409 without problem detail", () => {
    const message = auditEvidenceSealedManifestConflictMessage({
      message: "  ",
      problem: null,
      correlationId: null,
      httpStatus: 409,
      retryAfterSeconds: null,
    });

    expect(message).toContain("sealed manifest");
    expect(message?.length).toBeGreaterThan(20);
  });

  it("returns null for non-409 failures", () => {
    const message = auditEvidenceSealedManifestConflictMessage({
      message: "Not found",
      problem: null,
      correlationId: null,
      httpStatus: 404,
      retryAfterSeconds: null,
    });

    expect(message).toBeNull();
  });

  it("falls back to default sealed-manifest copy for 409 without problem detail", () => {
    const message = auditEvidenceSealedManifestConflictMessage({
      message: "",
      problem: null,
      correlationId: null,
      httpStatus: 409,
      retryAfterSeconds: null,
    });

    expect(message).toContain("sealed manifest");
    expect(formatAuditEvidenceSealedManifestAwareApiError({
      message: "",
      problem: null,
      correlationId: null,
      httpStatus: 409,
      retryAfterSeconds: null,
    })).toBe(message);
  });
});
