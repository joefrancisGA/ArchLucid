import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

const useSearchParams = vi.fn();

vi.mock("next/navigation", async (importOriginal) => {
  const actual = await importOriginal<typeof import("next/navigation")>();
  return {
    ...actual,
  useSearchParams: () => useSearchParams(),
  redirect: vi.fn(),
    permanentRedirect: vi.fn(),
    notFound: vi.fn(),
  };
});

const autoComparePhase = vi.hoisted(() => ({ value: "idle" as "idle" | "polling" | "redirecting" }));

vi.mock("@/hooks/useWhatIfBranchAutoCompare", () => ({
  useWhatIfBranchAutoCompare: () => autoComparePhase.value,
}));

import { WhatIfBranchCompareBanner } from "./WhatIfBranchCompareBanner";

describe("WhatIfBranchCompareBanner", () => {
  it("announces auto-compare polling status in a live region", () => {
    autoComparePhase.value = "polling";
    useSearchParams.mockReturnValue(new URLSearchParams("parentRunId=parent-run&autoCompare=1"));

    render(<WhatIfBranchCompareBanner currentRunId="branch-run" hasCurrentManifest />);

    const status = screen.getByTestId("what-if-branch-compare-status");
    expect(status).toHaveAttribute("role", "status");
    expect(status).toHaveAttribute("aria-live", "polite");
    expect(status).toHaveTextContent(/finalize/i);
  });

  it("renders compare link when parentRunId is present in the query string", () => {
    autoComparePhase.value = "idle";
    useSearchParams.mockReturnValue(new URLSearchParams("parentRunId=parent-run"));

    render(<WhatIfBranchCompareBanner currentRunId="branch-run" hasCurrentManifest={false} />);

    expect(screen.getByTestId("what-if-branch-compare-banner")).toBeInTheDocument();
    expect(screen.getByTestId("what-if-branch-compare-link")).toHaveAttribute(
      "href",
      "/insights/compare-two-reviews?leftRunId=parent-run&rightRunId=branch-run",
    );
  });

  it("renders nothing without parentRunId", () => {
    useSearchParams.mockReturnValue(new URLSearchParams());

    const { container } = render(<WhatIfBranchCompareBanner currentRunId="branch-run" />);

    expect(container).toBeEmptyDOMElement();
  });
});
