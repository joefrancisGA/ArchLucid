import { screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { DigestSubscriptionCreateForm } from "./DigestSubscriptionCreateForm";
import { renderWithOperatorQuery } from "@/testing/operator-query-test-helpers";

vi.mock("next/navigation", async (importOriginal) => {
  const { extendNextNavigationVitestMock } = await import("@/testing/next-navigation-vitest-mock");
  return extendNextNavigationVitestMock(importOriginal, {
    usePathname: () => "/architecture/digests",
    useSearchParams: () => new URLSearchParams(),
  });
});

describe("DigestSubscriptionCreateForm", () => {
  it("focuses the destination after a focus request expands the collapsed form", async () => {
    const props = {
      collapsedByDefault: true,
      canMutate: true,
      existingSubscriptions: [],
      prefillFrom: null,
      creating: false,
      createSuccess: false,
      onCreate: vi.fn(),
    };
    const { rerender } = renderWithOperatorQuery(<DigestSubscriptionCreateForm {...props} />);
    expect(screen.queryByLabelText("Email address (required)")).not.toBeInTheDocument();

    rerender(<DigestSubscriptionCreateForm {...props} focusRequestToken={1} />);

    expect(await screen.findByLabelText("Email address (required)")).toHaveFocus();
  });
});
