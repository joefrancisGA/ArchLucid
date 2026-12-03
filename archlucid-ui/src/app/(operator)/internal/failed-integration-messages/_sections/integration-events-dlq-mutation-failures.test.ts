import { act, renderHook } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";

import { showError, showSuccess } from "@/lib/toast";
import { useIntegrationEventsDlqMutations } from "./useIntegrationEventsDlqMutations";

const nav = vi.hoisted(() => ({
  router: { replace: vi.fn() },
  search: new URLSearchParams(),
}));

vi.mock("next/navigation", () => ({
  usePathname: () => "/internal/failed-integration-messages",
  useRouter: () => nav.router,
  useSearchParams: () => nav.search,
}));
vi.mock("@/lib/toast", () => ({ showError: vi.fn(), showSuccess: vi.fn() }));

afterEach(() => {
  vi.unstubAllGlobals();
  vi.clearAllMocks();
});

describe("dead-letter row mutation transport failures", () => {
  it.each([
    ["retry", "Retry failed"],
    ["suppress", "Suppress failed"],
  ] as const)("reports a failed %s and releases its pending state", async (action, title) => {
    vi.stubGlobal("fetch", vi.fn().mockRejectedValue(new TypeError("Failed to fetch")));
    const reload = vi.fn(async () => {});
    const { result } = renderHook(() => useIntegrationEventsDlqMutations({ canMutate: true, reload }));

    let rejection: unknown;
    await act(async () => {
      try {
        await result.current[action]("row-1");
      } catch (error) {
        rejection = error;
      }
    });

    expect(rejection).toBeUndefined();
    expect(showError).toHaveBeenCalledWith(title, expect.any(String));
    expect(showSuccess).not.toHaveBeenCalled();
    expect(reload).not.toHaveBeenCalled();
    expect(result.current.retryingId).toBeNull();
    expect(result.current.suppressingId).toBeNull();
  });
});
