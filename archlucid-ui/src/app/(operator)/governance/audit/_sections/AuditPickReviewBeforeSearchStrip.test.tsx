import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { AuditPickReviewBeforeSearchStrip } from "./AuditPickReviewBeforeSearchStrip";

vi.mock("@/components/WorkspaceActiveRunContext", () => ({
  useWorkspaceActiveRun: () => ({ activeRunId: "run-audit-1", setActiveRunId: () => undefined }),
}));

vi.mock("@/components/AskRunIdPicker", () => ({
  AskRunIdPicker: (props: { value: string; onChange: (value: string) => void }) => (
    <button type="button" data-testid="ask-run-id-picker" onClick={() => props.onChange("run-picked-1")}>
      {props.value}
    </button>
  ),
}));

describe("AuditPickReviewBeforeSearchStrip", () => {
  it("renders review picker guidance", () => {
    render(<AuditPickReviewBeforeSearchStrip selectedReviewId="" onSelectReview={() => undefined} />);

    expect(screen.getByTestId("audit-pick-review-before-search-strip")).toBeInTheDocument();
    expect(screen.getByText(/Pick a review before searching the audit trail/)).toBeInTheDocument();
    expect(screen.getByTestId("ask-run-id-picker")).toHaveTextContent("run-audit-1");
  });

  it("forwards a picked review without auto-selecting workspace", () => {
    const onSelectReview = vi.fn();
    render(<AuditPickReviewBeforeSearchStrip selectedReviewId="" onSelectReview={onSelectReview} />);

    expect(onSelectReview).not.toHaveBeenCalled();

    fireEvent.click(screen.getByTestId("ask-run-id-picker"));

    expect(onSelectReview).toHaveBeenCalledWith("run-picked-1");
  });
});
