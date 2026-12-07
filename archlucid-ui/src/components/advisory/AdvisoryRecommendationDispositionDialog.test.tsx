import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { AdvisoryRecommendationDispositionDialog } from "./AdvisoryRecommendationDispositionDialog";

describe("AdvisoryRecommendationDispositionDialog", () => {
  it.each(["close button", "Escape"])("keeps draft fields after %s during a save", (gesture) => {
    const onOpenChange = vi.fn();
    const onConfirm = vi.fn();
    const modal = (busy: boolean, errorMessage: string | null = null) => (
      <AdvisoryRecommendationDispositionDialog
        open
        actionLabel="Defer"
        busy={busy}
        errorMessage={errorMessage}
        onOpenChange={onOpenChange}
        onConfirm={onConfirm}
      />
    );
    const { rerender } = render(modal(false));
    const comment = screen.getByRole("textbox", { name: /comment/i });
    const rationale = screen.getByRole("textbox", { name: /rationale/i });
    fireEvent.change(comment, { target: { value: "Need owner input" } });
    fireEvent.change(rationale, { target: { value: "Confirm impact first" } });
    fireEvent.click(screen.getByTestId("advisory-recommendation-disposition-confirm"));
    expect(onConfirm).toHaveBeenCalledExactlyOnceWith("Need owner input", "Confirm impact first");

    rerender(modal(true));
    if (gesture === "Escape") {
      fireEvent.keyDown(document, { key: "Escape", code: "Escape" });
    } else {
      fireEvent.click(screen.getByRole("button", { name: "Close dialog" }));
    }

    expect(onOpenChange).not.toHaveBeenCalled();
    expect(comment).toHaveValue("Need owner input");
    expect(rationale).toHaveValue("Confirm impact first");

    rerender(modal(false, "Could not save. Try again."));
    fireEvent.click(screen.getByTestId("advisory-recommendation-disposition-confirm"));
    expect(onConfirm.mock.calls).toEqual([
      ["Need owner input", "Confirm impact first"],
      ["Need owner input", "Confirm impact first"],
    ]);
  });

  it("still discards the draft on an idle cancel", () => {
    const onOpenChange = vi.fn();
    render(
      <AdvisoryRecommendationDispositionDialog
        open
        actionLabel="Defer"
        busy={false}
        errorMessage={null}
        onOpenChange={onOpenChange}
        onConfirm={vi.fn()}
      />,
    );

    const comment = screen.getByRole("textbox", { name: /comment/i });
    fireEvent.change(comment, { target: { value: "A draft" } });
    fireEvent.click(screen.getByRole("button", { name: "Cancel" }));

    expect(onOpenChange).toHaveBeenCalledExactlyOnceWith(false);
    expect(comment).toHaveValue("");
  });
});
