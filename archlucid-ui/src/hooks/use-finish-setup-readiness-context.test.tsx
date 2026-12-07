import { renderHook } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import { useFinishSetupReadinessContext } from "@/hooks/use-finish-setup-readiness-context";
import { useHealthReadySummaryQuery } from "@/hooks/use-health-ready-summary-query";

vi.mock("@/components/operator/OperatorNavAuthorityProvider", () => ({
  useOperatorNavAuthority: () => ({
    currentPrincipal: { authorityRank: 0 },
    isAuthorityLoading: false,
  }),
}));

vi.mock("@/hooks/use-admin-identity-providers-bundle-query", () => ({
  useAdminIdentityProvidersBundleQuery: () => ({ data: undefined, isPending: true }),
}));

vi.mock("@/hooks/use-health-ready-summary-query", () => ({
  useHealthReadySummaryQuery: vi.fn(),
}));

describe("useFinishSetupReadinessContext", () => {
  beforeEach(() => vi.stubEnv("NEXT_PUBLIC_ARCHLUCID_SELF_HOSTED", "true"));
  afterEach(() => vi.unstubAllEnvs());

  it.each([
    [" hEaLtHy ", true, 1],
    ["Unhealthy", false, 0],
    ["Degraded", false, 0],
    ["Unknown", false, 0],
    ["OK", false, 0],
    [null, false, 0],
  ])("keeps self-hosted health readiness and progress correct for %s", (status, healthReady, readyCount) => {
    vi.mocked(useHealthReadySummaryQuery).mockReturnValue({
      data: status === null ? null : { status, entries: [] },
      isPending: false,
    } as ReturnType<typeof useHealthReadySummaryQuery>);

    const { result } = renderHook(useFinishSetupReadinessContext);

    expect(result.current).toMatchObject({
      phase: "ready",
      context: { healthReady, healthLoadFailed: status === null },
      readyCount,
      totalCount: 3,
    });
  });
});
