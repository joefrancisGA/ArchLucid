import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { ImpactPreviewBaselinePickerStrip } from "./ImpactPreviewBaselinePickerStrip";

vi.mock("@/components/WorkspaceActiveRunContext", () => ({
  useWorkspaceActiveRun: () => ({ activeRunId: "run-baseline-1", setActiveRunId: () => undefined }),
}));

vi.mock("@/components/AskRunIdPicker", () => ({
  AskRunIdPicker: (props: { value: string; onChange: (value: string) => void }) => (
    <button
      type="button"
      data-testid="impact-preview-baseline-picker-mock"
      onClick={() => props.onChange("run-baseline-picked")}
    >
      {props.value}
    </button>
  ),
}));

describe("ImpactPreviewBaselinePickerStrip", () => {
  it("renders baseline picker when options exist", () => {
    render(
      <ImpactPreviewBaselinePickerStrip
        baselineOptions={[{ runId: "run-baseline-1", label: "Q1 review" }]}
        selectedBaselineId={null}
        onSelectBaseline={() => undefined}
      />,
    );

    expect(screen.getByTestId("impact-preview-baseline-picker-strip")).toBeInTheDocument();
    expect(screen.getByTestId("impact-preview-baseline-picker-mock")).toHaveTextContent("run-baseline-1");
    expect(screen.getByTestId("impact-preview-open-latest-finalized")).toHaveAttribute(
      "href",
      "/architecture/reviews/run-baseline-1",
    );
  });

  it("forwards a picked baseline without auto-selecting workspace", () => {
    const onSelectBaseline = vi.fn();
    render(
      <ImpactPreviewBaselinePickerStrip
        baselineOptions={[{ runId: "run-baseline-1", label: "Q1 review" }]}
        selectedBaselineId={null}
        onSelectBaseline={onSelectBaseline}
      />,
    );

    expect(onSelectBaseline).not.toHaveBeenCalled();

    fireEvent.click(screen.getByTestId("impact-preview-baseline-picker-mock"));

    expect(onSelectBaseline).toHaveBeenCalledWith("run-baseline-picked");
  });

  it("returns null when no baseline options exist", () => {
    const { container } = render(
      <ImpactPreviewBaselinePickerStrip
        baselineOptions={[]}
        selectedBaselineId={null}
        onSelectBaseline={() => undefined}
      />,
    );

    expect(container).toBeEmptyDOMElement();
  });
});
