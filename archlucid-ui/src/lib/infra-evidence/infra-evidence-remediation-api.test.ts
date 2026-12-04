import { describe, expect, it, vi } from "vitest";

import { fetchRemediationInstanceDetail, fetchRemediationInstances } from "@/lib/infra-evidence/infra-evidence-remediation-api";
import { proxyJsonGet } from "@/lib/proxy-json-client";

vi.mock("@/lib/proxy-json-client", () => ({
  proxyJsonGet: vi.fn(),
}));

describe("infra-evidence-remediation-api", () => {
  it("preserves exact deployment digests and does not trust inconsistent current claims", async () => {
    const verifiedArtifactSha256 = "a".repeat(64), observedArtifactSha256 = "b".repeat(64);
    const current = { state: "current", verifiedArtifactSha256, observedArtifactSha256, observedUtc: "2026-12-01T00:00:00Z" };
    vi.mocked(proxyJsonGet)
      .mockResolvedValueOnce({ instance: { status: "Verified" }, deploymentProof: current })
      .mockResolvedValueOnce({ instance: { status: "Verified" }, deploymentProof: { ...current, state: "stale" } });
    expect((await fetchRemediationInstanceDetail("fixture")).deploymentProof?.state).toBe("unknown");
    expect((await fetchRemediationInstanceDetail("fixture")).deploymentProof).toEqual({ ...current, state: "stale" });
  });

  it("fetchRemediationInstances appends cloudResourceId when scoped", async () => {
    vi.mocked(proxyJsonGet).mockResolvedValueOnce([]);

    await fetchRemediationInstances({ cloudResourceId: "11111111-1111-1111-1111-111111111111" });

    expect(proxyJsonGet).toHaveBeenCalledWith(
      "/api/proxy/v1/infra-evidence/remediation-instances?cloudResourceId=11111111-1111-1111-1111-111111111111",
    );
  });

  it("fetchRemediationInstances appends findingId when scoped", async () => {
    vi.mocked(proxyJsonGet).mockResolvedValueOnce([]);

    await fetchRemediationInstances({ findingId: "22222222-2222-2222-2222-222222222222" });

    expect(proxyJsonGet).toHaveBeenCalledWith(
      "/api/proxy/v1/infra-evidence/remediation-instances?findingId=22222222-2222-2222-2222-222222222222",
    );
  });

  it("fetchRemediationInstances appends both cloudResourceId and findingId when scoped", async () => {
    vi.mocked(proxyJsonGet).mockResolvedValueOnce([]);

    await fetchRemediationInstances({
      cloudResourceId: "11111111-1111-1111-1111-111111111111",
      findingId: "22222222-2222-2222-2222-222222222222",
    });

    expect(proxyJsonGet).toHaveBeenCalledWith(
      "/api/proxy/v1/infra-evidence/remediation-instances?cloudResourceId=11111111-1111-1111-1111-111111111111&findingId=22222222-2222-2222-2222-222222222222",
    );
  });
});
