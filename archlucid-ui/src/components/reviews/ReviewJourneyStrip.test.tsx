import { render, screen, within } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import {
  resolveReviewJourneyStep,
  ReviewJourneyStrip,
  ReviewObjectSentence,
} from "./ReviewJourneyStrip";

describe("ReviewJourneyStrip", () => {
  it("shows the five-step journey and the current unfinished step", () => {
    render(<ReviewJourneyStrip currentStep="decisions" isSealed={false} />);

    const progress = screen.getByRole("region", { name: "Review progress" });
    expect(screen.getByText("Evidence")).toBeInTheDocument();
    expect(screen.getByText("Analyze")).toBeInTheDocument();
    expect(screen.getByText("Findings")).toBeInTheDocument();
    expect(screen.getByText("Decisions")).toBeInTheDocument();
    expect(screen.getByText("Share")).toBeInTheDocument();
    expect(screen.getByText("Record decisions before you can finalize.")).toBeInTheDocument();
    const steps = within(progress).getAllByRole("listitem");
    expect(steps.map((step) => step.textContent)).toEqual(["Evidence", "Analyze", "Findings", "Decisions", "Share"]);
    const currentSteps = steps.filter((step) => step.getAttribute("data-current") === "true");
    expect(currentSteps).toEqual([within(progress).getByText("Decisions")]);
    expect(currentSteps[0]).toHaveClass("font-semibold", "text-al-text-primary");
    expect(within(progress).getByText("Share")).not.toHaveClass("font-semibold");
  });

  it("hides progress after seal and uses the matching object sentence", () => {
    render(
      <>
        <ReviewJourneyStrip currentStep="share" isSealed />
        <ReviewObjectSentence isSealed />
      </>,
    );

    expect(screen.queryByTestId("review-journey-strip")).not.toBeInTheDocument();
    expect(screen.getByTestId("review-object-sentence")).toHaveTextContent(
      "This review is sealed. The architecture package is locked.",
    );
  });

  it("maps workspace status to a useful current step", () => {
    expect(resolveReviewJourneyStep({ kind: "draft", label: "Draft" })).toBe("evidence");
    expect(resolveReviewJourneyStep({ kind: "analysis-in-progress", label: "Analysis in progress" })).toBe("analyze");
    expect(resolveReviewJourneyStep({ kind: "review-complete", label: "Review complete" })).toBe("findings");
    expect(resolveReviewJourneyStep({ kind: "awaiting-decision", label: "Awaiting decision" })).toBe("decisions");
    expect(resolveReviewJourneyStep({ kind: "finalized", label: "Finalized" })).toBe("share");
  });
});
