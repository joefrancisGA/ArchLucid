import { describe, expect, it, vi } from "vitest";

import {
  createSecurityAssetAssertion,
  listSecurityAssetAssertions,
  renewSecurityAssetAssertion,
} from "@/lib/security-asset-assertion-api";

vi.mock("@/lib/proxy-json-client", () => ({
  proxyJsonGet: vi.fn(),
  proxyJsonPost: vi.fn(),
}));

import { proxyJsonGet, proxyJsonPost } from "@/lib/proxy-json-client";

describe("security-asset-assertion-api", () => {
  it("maps list rows without inventing status", async () => {
    vi.mocked(proxyJsonGet).mockResolvedValue([
      {
        assertionId: "11111111-1111-1111-1111-111111111111",
        cloudResourceId: "22222222-2222-2222-2222-222222222222",
        rationale: "because",
        expirationUtc: "2026-12-31T00:00:00Z",
        createdUtc: "2026-01-01T00:00:00Z",
        updatedUtc: "2026-01-01T00:00:00Z",
      },
    ]);

    const rows = await listSecurityAssetAssertions();

    expect(rows[0]?.status).toBeUndefined();
    expect(rows[0]?.evidenceReference).toBeNull();
  });

  it("posts renew to the asset-assertion renew route", async () => {
    vi.mocked(proxyJsonPost).mockResolvedValue(undefined);

    await renewSecurityAssetAssertion("11111111-1111-1111-1111-111111111111", {
      expirationUtc: "2026-12-31T00:00:00Z",
      approvedByActorKey: "approver",
    });

    expect(proxyJsonPost).toHaveBeenCalledWith(
      "/api/proxy/v1/operational-security/asset-assertions/11111111-1111-1111-1111-111111111111/renew",
      {
        expirationUtc: "2026-12-31T00:00:00Z",
        approvedByActorKey: "approver",
      },
    );
  });

  it("returns assertion id from create responses", async () => {
    vi.mocked(proxyJsonPost).mockResolvedValue({
      assertionId: "33333333-3333-3333-3333-333333333333",
    });

    const assertionId = await createSecurityAssetAssertion({
      cloudResourceId: "22222222-2222-2222-2222-222222222222",
      dataSensitivity: "Internal",
      regulatoryClass: "None",
      deploymentEnvironment: "NonProduction",
      businessCriticality: "Medium",
      isRevenueImpact: false,
      isPatientImpact: false,
      rationale: "x".repeat(20),
      expirationUtc: "2026-12-31T00:00:00Z",
      approvedByActorKey: "approver",
    });

    expect(assertionId).toBe("33333333-3333-3333-3333-333333333333");
  });
});