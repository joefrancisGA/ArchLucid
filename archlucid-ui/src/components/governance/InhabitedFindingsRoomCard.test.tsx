import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

vi.mock("@/hooks/use-review-presenter-elicitation", () => ({
  useReviewPresenterElicitation: () => ({
    primaryQuestion: null,
    readyToFinalize: false,
    questionsBlockedReason: "Draft questions are blocked until the lease is released.",
    questionsLoading: false,
    questionsFailure: null,
  }),
}));

vi.mock("@/components/reviews/ReviewRoomElicitationPanel", () => ({
  ReviewRoomElicitationPanel: () => (
    <p data-testid="review-presenter-questions-blocked-reason">
      Draft questions are blocked until the lease is released.
    </p>
  ),
}));

import { InhabitedFindingsRoomCard } from "@/components/governance/InhabitedFindingsRoomCard";

describe("InhabitedFindingsRoomCard (ASPECTS-FE-D-45819)", () => {
  it("still renders blocked-question honesty instead of hiding the room card", () => {
    render(
      <InhabitedFindingsRoomCard
        architectureDisplayName="Payments platform"
        architectureRequestId="draft-1"
        scopedRunId="run-1"
        scopedRunTitle="September review"
      />,
    );

    expect(screen.getByTestId("inhabited-findings-room-card")).toBeInTheDocument();
    expect(screen.getByTestId("review-presenter-questions-blocked-reason")).toHaveTextContent(
      "Draft questions are blocked until the lease is released.",
    );
  });
});