import { render } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { PolicyPackDetailNextPackFooterClient } from "./PolicyPackDetailNextPackFooterClient";

const listPolicyPacks = vi.hoisted(() => vi.fn());

vi.mock("@/lib/api", () => ({
  listPolicyPacks,
}));

vi.mock("next/navigation", () => ({
  usePathname: () => "/compliance/policy-packs/pack-1",
}));

describe("PolicyPackDetailNextPackFooterClient", () => {
  it("does not update state after unmount when the pack list rejects", async () => {
    let rejectList: ((reason: Error) => void) | undefined;
    listPolicyPacks.mockReturnValue(
      new Promise<never>((_resolve, reject) => {
        rejectList = reject;
      }),
    );

    const { unmount } = render(<PolicyPackDetailNextPackFooterClient policyPackId="pack-1" />);
    unmount();

    expect(rejectList).toBeDefined();
    rejectList?.(new Error("network"));
    await Promise.resolve();
    await Promise.resolve();
  });
});
