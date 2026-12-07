import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { ExecDigestPickReviewBeforeSchedulingStrip } from "./ExecDigestPickReviewBeforeSchedulingStrip";

vi.mock("@/components/WorkspaceActiveRunContext", () => ({
  useWorkspaceActiveRun: () => ({ activeRunId: "run-digest-schedule-1" }),
}));

vi.mock("@/components/AskRunIdPicker", () => ({
  AskRunIdPicker: (props: { value: string }) => <div data-testid="ask-run-id-picker">{props.value}</div>,
}));

describe("ExecDigestPickReviewBeforeSchedulingStrip", () => {
  it("scopes URL review to workspace default when none is selected", () => {
    const onSelectReview = vi.fn();

    render(<ExecDigestPickReviewBeforeSchedulingStrip selectedReviewId="" onSelectReview={onSelectReview} />);

    expect(onSelectReview).toHaveBeenCalledWith("run-digest-schedule-1");
    expect(screen.getByTestId("ask-run-id-picker")).toHaveTextContent("run-digest-schedule-1");
  });
});