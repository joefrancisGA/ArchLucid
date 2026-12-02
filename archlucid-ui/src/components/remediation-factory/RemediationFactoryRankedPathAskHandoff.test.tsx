import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import { RemediationFactoryRankedPathAskHandoff } from "./RemediationFactoryRankedPathAskHandoff";

describe("RemediationFactoryRankedPathAskHandoff", () => {
  it("links Ask with securityEvidencePathId", () => {
    render(
      <RemediationFactoryRankedPathAskHandoff
        testId="ranked-path-ask"
        snapshotId="11111111-1111-1111-1111-111111111111"
        securityEvidencePathId="22222222-2222-2222-2222-222222222222"
      />,
    );
    expect(screen.getByTestId("ranked-path-ask-link").getAttribute("href")).toContain(
      "securityEvidencePathId=22222222-2222-2222-2222-222222222222",
    );
  });

  it("passes hubTab to Ask href", () => {
    render(
      <RemediationFactoryRankedPathAskHandoff
        testId="ranked-path-ask"
        snapshotId="11111111-1111-1111-1111-111111111111"
        securityEvidencePathId="22222222-2222-2222-2222-222222222222"
        hubTab="drift"
      />,
    );
    expect(screen.getByTestId("ranked-path-ask-link").getAttribute("href")).toContain("tab=drift");
  });

  it("names a partial capture when the path and snapshot are already selected", () => {
    render(
      <RemediationFactoryRankedPathAskHandoff
        testId="ranked-path-ask"
        snapshotId="11111111-1111-1111-1111-111111111111"
        securityEvidencePathId="22222222-2222-2222-2222-222222222222"
        disabled
      />,
    );

    const line = screen.getByTestId("ranked-path-ask-disabled");

    expect(line).toHaveTextContent(
      "Ask stays off for this path while the latest capture is partial. Selecting the path again does not ground Ask.",
    );
    expect(line).not.toHaveTextContent("Select a ranked path");
  });

  it("names a missing snapshot when the path is already selected", () => {
    render(
      <RemediationFactoryRankedPathAskHandoff
        testId="ranked-path-ask"
        snapshotId={null}
        securityEvidencePathId="22222222-2222-2222-2222-222222222222"
      />,
    );

    expect(screen.getByTestId("ranked-path-ask-disabled")).toHaveTextContent(
      "This ranked path has no capture snapshot, so Ask cannot ground on stored path evidence.",
    );
  });

  it("asks for a path when none is selected", () => {
    render(
      <RemediationFactoryRankedPathAskHandoff
        testId="ranked-path-ask"
        snapshotId={null}
        securityEvidencePathId={null}
      />,
    );

    expect(screen.getByTestId("ranked-path-ask-disabled")).toHaveTextContent(
      "Select a ranked path before Ask can ground on stored path evidence.",
    );
  });
});
