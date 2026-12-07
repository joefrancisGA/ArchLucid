import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { DevTestingQuickJumpLinks } from "@/components/dev-testing/DevTestingQuickJumpLinks";
import { buildEmptyDevTestingQuickJumpSnapshot } from "@/lib/load-dev-testing-quick-jump-snapshot";

describe("DevTestingQuickJumpLinks", () => {
  it("shows load failure copy instead of empty-cluster placeholders", () => {
    const onRetry = vi.fn();

    render(
      <DevTestingQuickJumpLinks
        snapshot={buildEmptyDevTestingQuickJumpSnapshot([])}
        loading={false}
        loadError
        onRetry={onRetry}
      />,
    );

    expect(screen.getByRole("alert")).toHaveTextContent(/could not be loaded/i);
    expect(screen.queryByText(/No improvement plans yet/)).toBeNull();

    fireEvent.click(screen.getByTestId("dev-quick-jump-retry"));

    expect(onRetry).toHaveBeenCalledTimes(1);
  });
});