import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { DigestSubscriptionsPickReviewBeforeCreatingStrip } from "./DigestSubscriptionsPickReviewBeforeCreatingStrip";

vi.mock("@/components/WorkspaceActiveRunContext", () => ({
  useWorkspaceActiveRun: () => ({ activeRunId: "run-digest-sub-1" }),
}));

vi.mock("@/components/AskRunIdPicker", () => ({
  AskRunIdPicker: (props: { value: string }) => <div data-testid="ask-run-id-picker">{props.value}</div>,
}));

describe("DigestSubscriptionsPickReviewBeforeCreatingStrip", () => {
  it("scopes URL review to workspace default when none is selected", () => {
    const onSelectReview = vi.fn();

    render(<DigestSubscriptionsPickReviewBeforeCreatingStrip selectedReviewId="" onSelectReview={onSelectReview} />);

    expect(onSelectReview).toHaveBeenCalledWith("run-digest-sub-1");
    expect(screen.getByTestId("ask-run-id-picker")).toHaveTextContent("run-digest-sub-1");
  });
});