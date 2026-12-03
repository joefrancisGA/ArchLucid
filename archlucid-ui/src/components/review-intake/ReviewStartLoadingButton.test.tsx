import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { ReviewStartLoadingButton } from "@/components/review-intake/ReviewStartLoadingButton";
import { REVIEW_START_PREPARING_LABEL } from "@/lib/review-start-progress-copy";

describe("ReviewStartLoadingButton", () => {
  it("shows a spinner and loading label while active", () => {
    const onClick = vi.fn();
    render(
      <ReviewStartLoadingButton
        idleLabel="Start architecture review"
        loadingLabel={REVIEW_START_PREPARING_LABEL}
        isLoading={true}
        onClick={onClick}
      />,
    );

    const button = screen.getByRole("button", { name: REVIEW_START_PREPARING_LABEL });
    expect(button).toBeDisabled();
    expect(button).toHaveAttribute("aria-busy", "true");
    fireEvent.click(button);
    expect(onClick).not.toHaveBeenCalled();
  });

  it("keeps the idle label when not loading", () => {
    const onClick = vi.fn();
    render(
      <ReviewStartLoadingButton
        idleLabel="Start architecture review"
        loadingLabel={REVIEW_START_PREPARING_LABEL}
        isLoading={false}
        onClick={onClick}
      />,
    );

    const button = screen.getByRole("button", { name: "Start architecture review" });
    fireEvent.click(button);
    expect(onClick).toHaveBeenCalledTimes(1);
    expect(button).toHaveAttribute("data-loading", "false");
  });
});
