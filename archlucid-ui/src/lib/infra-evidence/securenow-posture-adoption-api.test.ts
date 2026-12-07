import { beforeEach, describe, expect, it, vi } from "vitest";

import { adoptSecureNowPostureBaseline, isExactPostureObservation } from "./securenow-posture-adoption-api";
import { proxyJsonPost } from "@/lib/proxy-json-client";

vi.mock("@/lib/proxy-json-client", () => ({ proxyJsonPost: vi.fn() }));

const CAPTURE = "eec9963b-bd97-41e7-b4f6-01e19b5184ef";
const PROJECTION = "a".repeat(64);

describe("securenow posture baseline adoption API", () => {
  beforeEach(() => {
    vi.mocked(proxyJsonPost).mockReset();
  });

  it("rejects incomplete observation pins before calling the proxy", async () => {
    await expect(adoptSecureNowPostureBaseline({ captureId: CAPTURE, projectionSha256: "short" }))
      .rejects.toThrow(/exact posture observation/i);
    expect(proxyJsonPost).not.toHaveBeenCalled();
  });

  it("posts snapshot, Security kind, and projection header without DesignatedBy", async () => {
    vi.mocked(proxyJsonPost).mockResolvedValue({ succeeded: true, baselineId: "cc2977a4-9e15-4ab5-9625-fe5d032e7485" });

    const baselineId = await adoptSecureNowPostureBaseline({ captureId: CAPTURE, projectionSha256: PROJECTION });

    expect(baselineId).toBe("cc2977a4-9e15-4ab5-9625-fe5d032e7485");
    expect(proxyJsonPost).toHaveBeenCalledWith(
      "/api/proxy/v1/infra-evidence/azure-inventory/baselines",
      { snapshotId: CAPTURE, baselineKind: 2 },
      { headers: { "SecureNow-Posture-Projection": PROJECTION }, cache: "no-store" },
    );
    expect(JSON.stringify(proxyJsonPost.mock.calls[0]?.[1] ?? {})).not.toContain("DesignatedBy");
  });

  it("never treats a malformed projection as exact", () => {
    expect(isExactPostureObservation({ captureId: CAPTURE, projectionSha256: PROJECTION })).toBe(true);
    expect(isExactPostureObservation({ captureId: CAPTURE, projectionSha256: "not-hex" })).toBe(false);
  });
});