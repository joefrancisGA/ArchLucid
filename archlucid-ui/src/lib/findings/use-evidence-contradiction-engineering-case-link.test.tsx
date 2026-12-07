import { renderHook, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { AUTHORITY_RANK } from "@/lib/nav-authority";

const getEvidenceContradictionEngineeringCaseLinkMock = vi.fn();

vi.mock("@/lib/api/evidence-contradiction-engineering-case-link-api", () => ({
  getEvidenceContradictionEngineeringCaseLink: (...args: unknown[]) =>
    getEvidenceContradictionEngineeringCaseLinkMock(...args),
  evidenceContradictionEngineeringImpactsProxyHref: (path: string) => `/api/proxy${path}`,
}));

vi.mock("@/components/operator/OperatorNavAuthorityProvider", () => ({
  useOperatorNavAuthority: () => ({
    callerAuthorityRank: AUTHORITY_RANK.AdminAuthority,
    isAuthorityLoading: false,
  }),
}));

import { useEvidenceContradictionEngineeringCaseLink } from "./use-evidence-contradiction-engineering-case-link";

const runId = "f0011500-0000-4000-8000-000000000001";
const findingId = "finding-hub";
const snapshotId = "11111111-1111-1111-1111-111111111111";
const impactsPath = "/v1/internal/engineering/coverage-gaps/11111111-1111-4111-8111-111111111111/impacts";

describe("useEvidenceContradictionEngineeringCaseLink", () => {
  beforeEach(() => {
    getEvidenceContradictionEngineeringCaseLinkMock.mockReset();
    getEvidenceContradictionEngineeringCaseLinkMock.mockResolvedValue({
      engineeringImpactsPath: impactsPath,
    });
  });

  it("builds engineering impacts shell href with snapshotId when API resolves impacts path", async () => {
    const { result } = renderHook(() =>
      useEvidenceContradictionEngineeringCaseLink(runId, findingId, snapshotId),
    );

    await waitFor(() => {
      expect(result.current.href).not.toBeNull();
    });

    expect(result.current.href).toContain("snapshotId=");
    expect(result.current.href).toContain(encodeURIComponent(snapshotId));
    expect(result.current.href).toContain("findingId=finding-hub");
  });
});