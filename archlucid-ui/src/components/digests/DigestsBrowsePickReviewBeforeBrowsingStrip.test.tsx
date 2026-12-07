import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { DigestsBrowsePickReviewBeforeBrowsingStrip } from "./DigestsBrowsePickReviewBeforeBrowsingStrip";

vi.mock("@/components/WorkspaceActiveRunContext", () => ({
  useWorkspaceActiveRun: () => ({ activeRunId: "run-digest-browse-1" }),
}));

vi.mock("@/components/AskRunIdPicker", () => ({
  AskRunIdPicker: (props: { value: string }) => <div data-testid="ask-run-id-picker">{props.value}</div>,
}));

describe("DigestsBrowsePickReviewBeforeBrowsingStrip", () => {
  it("scopes URL review to workspace default when none is selected", () => {
    const onSelectReview = vi.fn();

    render(<DigestsBrowsePickReviewBeforeBrowsingStrip selectedReviewId="" onSelectReview={onSelectReview} />);

    expect(onSelectReview).toHaveBeenCalledWith("run-digest-browse-1");
    expect(screen.getByTestId("ask-run-id-picker")).toHaveTextContent("run-digest-browse-1");
  });
});