import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { DEFAULT_FINDING_JOB_VIEW } from "@/lib/findings/finding-job-view";

vi.mock("next/navigation", () => ({
  usePathname: () => "/architecture/reviews/run-1",
}));

vi.mock("@/lib/navigation/replace-if-href-changed", () => ({
  readWindowLocationSearch: () => "",
}));

import { FindingJobViewToggleBar } from "@/components/findings/FindingJobViewToggleBar";

describe("FindingJobViewToggleBar", () => {
  it("marks the active job view chip with aria-current=true rather than page", () => {
    render(
      <FindingJobViewToggleBar
        jobView={DEFAULT_FINDING_JOB_VIEW}
        onJobViewChange={() => undefined}
        reviewFindings={[]}
      />,
    );

    expect(screen.getByTestId(`finding-job-view-${DEFAULT_FINDING_JOB_VIEW}`)).toHaveAttribute(
      "aria-current",
      "true",
    );
  });
});