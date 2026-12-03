import { screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { PersistentWorkspaceNextActionStrip } from "@/components/usability/PersistentWorkspaceNextActionStrip";
import { CORE_PILOT_STEPS } from "@/lib/core-pilot-steps";
import { PERSISTENT_WORKSPACE_FIRST_REVIEW_HEADLINE } from "@/lib/persistent-workspace-next-action";
import { renderWithOperatorQuery } from "@/testing/render-with-operator-query";

const progressFixture = vi.hoisted(() => ({ completedCount: 0 }));

vi.mock("@/lib/use-core-pilot-derived-step-status", () => ({
  useCorePilotDerivedStepStatus: () => ({
    isPending: false,
    nextStepIndex: progressFixture.completedCount,
    progress: {
      allDone: false,
      completedCount: progressFixture.completedCount,
      totalCount: CORE_PILOT_STEPS.length,
      nextStepIndex: progressFixture.completedCount,
    },
    statuses: CORE_PILOT_STEPS.map((_, index) =>
      index < progressFixture.completedCount ? "done" : "not-started",
    ),
  }),
}));

vi.mock("@/lib/use-core-pilot-commit-presentation-context", () => ({
  useCorePilotCommitPresentationContext: () => ({
    hasCommittedManifest: false,
    latestCommittedRunId: null,
  }),
}));

vi.mock("@/lib/workspace-mode/use-teaching-chrome-visible", () => ({
  useTeachingChromeVisible: () => true,
}));

vi.mock("next/navigation", async (importOriginal) => {
  const { extendNextNavigationVitestMock } = await import("@/testing/next-navigation-vitest-mock");

  return extendNextNavigationVitestMock(importOriginal, {
    usePathname: () => "/architecture/reviews",
  });
});

describe("PersistentWorkspaceNextActionStrip", () => {
  beforeEach(() => {
    progressFixture.completedCount = 0;
  });
  it("labels workspace progress and exposes all seven steps in a disclosure", async () => {
    renderWithOperatorQuery(<PersistentWorkspaceNextActionStrip />);

    await waitFor(() => {
      expect(screen.getByText(PERSISTENT_WORKSPACE_FIRST_REVIEW_HEADLINE)).toBeInTheDocument();
    });
    expect(screen.getByText(`0 of ${CORE_PILOT_STEPS.length} steps complete`)).toBeInTheDocument();
    expect(screen.getByTestId("persistent-workspace-next-step-label")).toBeInTheDocument();
    expect(screen.getByTestId("persistent-workspace-first-review-step-0")).toHaveTextContent(
      CORE_PILOT_STEPS[0].title,
    );
    expect(screen.getByTestId("persistent-workspace-first-review-steps-disclosure")).toBeInTheDocument();
    expect(screen.getByRole("link", { name: "Open first review guide" })).toHaveAttribute(
      "href",
      "/architecture/first-review-guide",
    );
  });

  it("renders the step count and a progress meter so completion is readable at a glance", async () => {
    renderWithOperatorQuery(<PersistentWorkspaceNextActionStrip />);

    const countLabel = `0 of ${CORE_PILOT_STEPS.length} steps complete`;

    await waitFor(() => {
      expect(screen.getByTestId("persistent-workspace-progress-count")).toHaveTextContent(countLabel);
    });

    const meter = screen.getByTestId("persistent-workspace-progress-meter");

    expect(meter).toHaveAttribute("role", "progressbar");
    expect(meter).toHaveAttribute("aria-valuenow", "0");
    expect(meter).toHaveAttribute("aria-valuetext", countLabel);
    expect(meter).toHaveAccessibleName(PERSISTENT_WORKSPACE_FIRST_REVIEW_HEADLINE);
  });

  it("reflects partial completion in the progress meter and accessible text", async () => {
    progressFixture.completedCount = 2;
    renderWithOperatorQuery(<PersistentWorkspaceNextActionStrip />);

    const meter = await screen.findByRole("progressbar", { name: "First review progress" });
    expect(meter).toHaveAttribute("aria-valuenow", "29");
    expect(meter).toHaveAttribute("aria-valuetext", "2 of 7 steps complete");
    expect(screen.getByTestId("persistent-workspace-progress-count")).toHaveTextContent("2 of 7 steps complete");
  });
});
