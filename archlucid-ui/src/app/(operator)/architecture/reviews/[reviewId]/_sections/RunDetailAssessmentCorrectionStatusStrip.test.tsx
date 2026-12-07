import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { RunDetailAssessmentCorrectionStatusStrip } from "./RunDetailAssessmentCorrectionStatusStrip";

vi.mock("@/components/governance/AssessmentCorrectionStatusPanel", () => ({
  AssessmentCorrectionStatusPanel: (panelProps: {
    autoLoad?: boolean;
    initialOriginalAssessmentId?: string;
  }) => (
    <div
      data-testid="assessment-correction-status-panel-mock"
      data-auto-load={panelProps.autoLoad === true ? "true" : "false"}
      data-assessment-id={panelProps.initialOriginalAssessmentId ?? ""}
    />
  ),
}));

vi.mock("@/hooks/use-operator-scope-query-key", () => ({
  useOperatorScopeQueryKey: () => ({ tenantId: "t", workspaceId: "w", projectId: "p" }),
}));

describe("RunDetailAssessmentCorrectionStatusStrip", () => {
  it("renders nothing without a manifest id", () => {
    const { container } = render(<RunDetailAssessmentCorrectionStatusStrip manifestId={null} />);
    expect(container.textContent).toBe("");
  });

  it("shows honesty strip when only manifest id is known", () => {
    render(<RunDetailAssessmentCorrectionStatusStrip manifestId="manifest-uuid-1" />);
    expect(screen.getByTestId("run-detail-assessment-correction-honesty")).toBeTruthy();
    expect(screen.getByRole("link", { name: "Open sealed records" })).toHaveAttribute("href", "/governance/sealed-records");
  });

  it("auto-loads the panel when assessment pin props validate", () => {
    render(
      <RunDetailAssessmentCorrectionStatusStrip
        manifestId="manifest-uuid-1"
        assessmentId="11111111-1111-1111-1111-111111111111"
        descriptorSha256={"b".repeat(64)}
      />,
    );
    const panel = screen.getByTestId("assessment-correction-status-panel-mock");
    expect(panel.getAttribute("data-auto-load")).toBe("true");
    expect(panel.getAttribute("data-assessment-id")).toBe("11111111-1111-1111-1111-111111111111");
  });
});