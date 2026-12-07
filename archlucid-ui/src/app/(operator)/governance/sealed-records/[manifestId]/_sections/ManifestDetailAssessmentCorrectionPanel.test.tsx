import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { ManifestDetailAssessmentCorrectionPanel } from "./ManifestDetailAssessmentCorrectionPanel";

vi.mock("@/components/governance/AssessmentCorrectionStatusPanel", () => ({
  AssessmentCorrectionStatusPanel: (props: {
    readonly initialOriginalAssessmentId?: string | null;
    readonly initialOriginalDescriptorSha256?: string | null;
    readonly autoLoad?: boolean;
  }) => (
    <div
      data-testid="manifest-detail-assessment-correction-panel-stub"
      data-assessment-id={props.initialOriginalAssessmentId ?? ""}
      data-descriptor={props.initialOriginalDescriptorSha256 ?? ""}
      data-auto-load={props.autoLoad === true ? "true" : "false"}
    />
  ),
}));

describe("ManifestDetailAssessmentCorrectionPanel", () => {
  const runId = "f0011000-0000-4000-8000-000000000010";
  const manifestHash = "b".repeat(64);

  it("auto-loads FND-110 panel when manifest hash pins assessment correction", () => {
    render(<ManifestDetailAssessmentCorrectionPanel runId={runId} manifestHash={manifestHash} />);

    const stub = screen.getByTestId("manifest-detail-assessment-correction-panel-stub");
    expect(stub).toHaveAttribute("data-auto-load", "true");
    expect(stub).toHaveAttribute("data-assessment-id", runId);
    expect(stub).toHaveAttribute("data-descriptor", manifestHash);
  });

  it("renders nothing when descriptor pin is not a SHA-256 digest", () => {
    const { container } = render(
      <ManifestDetailAssessmentCorrectionPanel runId={runId} manifestHash="not-a-digest" />,
    );

    expect(container).toBeEmptyDOMElement();
  });
});