import { act, renderHook } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import {
  type UseDigestSubscriptionsContentToggleArgs,
  useDigestSubscriptionsContentToggle,
} from "./use-digest-subscriptions-content-toggle";

const navigation = vi.hoisted(() => ({
  search: new URLSearchParams(),
  router: { replace: vi.fn() },
}));

vi.mock("next/navigation", () => ({
  usePathname: () => "/architecture/digests",
  useRouter: () => navigation.router,
  useSearchParams: () => navigation.search,
}));
vi.mock("@/hooks/use-operate-capability", () => ({ useOperateCapability: () => true }));
vi.mock("@/lib/api", () => ({ toggleDigestSubscription: vi.fn() }));

const items = [
  { subscriptionId: "email", name: "Team email", isEnabled: true },
  { subscriptionId: "webhook", name: "Team webhook", isEnabled: true },
];
const list = {
  items,
  rememberSubscription: vi.fn(),
  subscriptionsQuery: { refetch: vi.fn() },
} as unknown as UseDigestSubscriptionsContentToggleArgs["list"];

describe("useDigestSubscriptionsContentToggle", () => {
  beforeEach(() => {
    navigation.search = new URLSearchParams("tab=subscriptions");
    navigation.router.replace.mockClear();
  });

  it("keeps an open or dismissed confirmation while the router is still acknowledging it", async () => {
    const { result, rerender } = renderHook(() => useDigestSubscriptionsContentToggle({ list }));

    await act(async () => result.current.onToggle("email", true, "Team email"));
    expect(result.current.pendingPause?.subscriptionId).toBe("email");
    expect(navigation.router.replace).toHaveBeenLastCalledWith(
      "/architecture/digests?tab=subscriptions&pauseSubId=email",
      { scroll: false },
    );

    navigation.search = new URLSearchParams("tab=subscriptions&pauseSubId=email");
    rerender();
    act(() => result.current.setPendingPause(null));
    expect(result.current.pendingPause).toBeNull();
    expect(navigation.router.replace).toHaveBeenLastCalledWith(
      "/architecture/digests?tab=subscriptions",
      { scroll: false },
    );
  });

  it("does not keep the previous confirmation when the URL selects an unavailable destination", () => {
    navigation.search = new URLSearchParams("tab=subscriptions&pauseSubId=email");
    const { result, rerender } = renderHook(() => useDigestSubscriptionsContentToggle({ list }));
    expect(result.current.pendingPause?.subscriptionId).toBe("email");

    navigation.search = new URLSearchParams("tab=subscriptions&pauseSubId=unknown");
    rerender();

    expect(result.current.pendingPause).toBeNull();
    expect(navigation.router.replace).not.toHaveBeenCalled();
  });
});
