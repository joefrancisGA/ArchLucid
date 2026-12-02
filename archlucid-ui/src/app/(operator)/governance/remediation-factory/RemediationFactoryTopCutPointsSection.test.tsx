import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import type { SecurityEvidencePathCutPoint } from "@/lib/security-evidence-path-types";

import { RemediationFactoryTopCutPointsSection } from "./RemediationFactoryTopCutPointsSection";

function baseCutPoint(overrides: Partial<SecurityEvidencePathCutPoint> = {}): SecurityEvidencePathCutPoint {
  return {
    cutPointId: "cut-1",
    cutKind: "Node",
    cutOrder: 1,
    fromNodeLabel: "mi-worker",
    toNodeLabel: null,
    edgeType: null,
    explanationSummary: "SA10-cut-v1: removing node mi-worker collapses 3 ranked path(s).",
    suggestedPatternKey: "network.restrict-public",
    operationalCostClass: "RoleAssignment",
    pathsCollapsedCount: 3,
    leverageScore: 9,
    collapsedPathIds: ["11111111-1111-1111-1111-111111111111"],
    ...overrides,
  };
}

describe("RemediationFactoryTopCutPointsSection", () => {
  it("renders cut points and selects a collapsed path", () => {
    const onSelectPath = vi.fn();

    render(
      <RemediationFactoryTopCutPointsSection
        cutPoints={[baseCutPoint()]}
        isLoading={false}
        isError={false}
        isFetching={false}
        isSuccess={true}
        refetch={vi.fn()}
        selectedPathId={null}
        onSelectPath={onSelectPath}
        productLine="architecture"
      />,
    );

    expect(screen.getByTestId("remediation-factory-top-cut-points")).toBeInTheDocument();
    expect(screen.getByTestId("remediation-factory-top-cut-point-1")).toHaveTextContent("mi-worker");
    expect(screen.getByTestId("remediation-factory-top-cut-point-1")).toHaveTextContent(
      "Destination endpoint was not stored",
    );
    expect(screen.getByRole("link", { name: "network.restrict-public" })).toHaveAttribute(
      "href",
      "/governance/remediation-patterns",
    );

    fireEvent.click(screen.getByRole("button", { name: "Highlight path" }));
    expect(onSelectPath).toHaveBeenCalledWith("11111111-1111-1111-1111-111111111111");
  });

  it("keeps the destination endpoint when the source endpoint is missing", () => {
    render(
      <RemediationFactoryTopCutPointsSection
        cutPoints={[baseCutPoint({ fromNodeLabel: null, toNodeLabel: "storage-account" })]}
        isLoading={false}
        isError={false}
        isFetching={false}
        isSuccess={true}
        refetch={vi.fn()}
        selectedPathId={null}
        onSelectPath={vi.fn()}
        productLine="architecture"
      />,
    );

    expect(screen.getByTestId("remediation-factory-top-cut-point-1")).toHaveTextContent(
      "Source endpoint was not stored. → storage-account",
    );
  });

  it("shows empty state when no cut points", () => {
    render(
      <RemediationFactoryTopCutPointsSection
        cutPoints={[]}
        isLoading={false}
        isError={false}
        isFetching={false}
        isSuccess={true}
        refetch={vi.fn()}
        selectedPathId={null}
        onSelectPath={vi.fn()}
        productLine="architecture"
      />,
    );

    expect(screen.getByText(/No cut points were computed/)).toBeInTheDocument();
  });

  it("opens the remediation pattern registry for a suggested pattern key", () => {
    const cutPoints = [baseCutPoint()];
    const { rerender } = render(
      <RemediationFactoryTopCutPointsSection
        cutPoints={cutPoints}
        isLoading={false}
        isError={false}
        isFetching={false}
        isSuccess={true}
        refetch={vi.fn()}
        selectedPathId={null}
        onSelectPath={vi.fn()}
        productLine="security"
      />,
    );

    expect(screen.getByRole("link", { name: "network.restrict-public" })).toHaveAttribute(
      "href",
      "/security/remediation-patterns",
    );
    expect(screen.getByRole("link", { name: "network.restrict-public" }).getAttribute("href")).not.toMatch(
      /^\/insights\/patterns\//,
    );

    rerender(
      <RemediationFactoryTopCutPointsSection
        cutPoints={cutPoints}
        isLoading={false}
        isError={false}
        isFetching={false}
        isSuccess={true}
        refetch={vi.fn()}
        selectedPathId={null}
        onSelectPath={vi.fn()}
        productLine="architecture"
      />,
    );

    expect(screen.getByRole("link", { name: "network.restrict-public" })).toHaveAttribute(
      "href",
      "/governance/remediation-patterns",
    );
  });

  it("calls the short cut-point node a resource name", () => {
    render(
      <RemediationFactoryTopCutPointsSection
        cutPoints={[baseCutPoint({ fromNodeLabel: null, toNodeLabel: "storage-account" })]}
        isLoading={false}
        isError={false}
        isFetching={false}
        isSuccess={true}
        refetch={vi.fn()}
        selectedPathId={null}
        onSelectPath={vi.fn()}
        productLine="architecture"
      />,
    );

    const row = screen.getByTestId("remediation-factory-top-cut-point-1");

    expect(row).toHaveTextContent("Resource name: storage-account");
    expect(row).not.toHaveTextContent("Resource id:");
    expect(screen.getByRole("button", { name: "Copy cut-point resource name" })).toBeInTheDocument();
  });

  it("names the stored operational cost", () => {
    render(
      <RemediationFactoryTopCutPointsSection
        cutPoints={[
          baseCutPoint({
            operationalCostClass: "NetworkNsG",
            explanationSummary:
              "SA10-cut-v1: removing node storage collapses 2 ranked path(s) with operational cost NetworkNsG (leverage 1.2).",
          }),
        ]}
        isLoading={false}
        isError={false}
        isFetching={false}
        isSuccess={true}
        refetch={vi.fn()}
        selectedPathId={null}
        onSelectPath={vi.fn()}
        productLine="security"
      />,
    );

    const card = screen.getByTestId("remediation-factory-top-cut-point-1");

    expect(card).toHaveTextContent("operational cost a network security group");
    expect(card).not.toHaveTextContent("NetworkNsG");
  });

  it("highlights the selected path on the primary button when it is not first", () => {
    const first = "path-first";
    const selected = "path-selected";

    render(
      <RemediationFactoryTopCutPointsSection
        cutPoints={[baseCutPoint({ collapsedPathIds: [first, selected] })]}
        isLoading={false}
        isError={false}
        isFetching={false}
        isSuccess={true}
        refetch={vi.fn()}
        selectedPathId={selected}
        onSelectPath={vi.fn()}
        productLine="architecture"
      />,
    );

    const primaryButton = screen.getByRole("button", { name: "Highlight path" });
    expect(primaryButton).toHaveAttribute("aria-pressed", "true");
    expect(screen.getByRole("button", { name: "Copy path id for this cut point" })).toBeInTheDocument();
    expect(screen.getByText(selected)).toBeInTheDocument();

    const chips = screen.getByTestId("remediation-factory-cut-point-collapsed-chips-cut-1");
    expect(chips).toHaveTextContent(first);
    expect(chips).not.toHaveTextContent(selected);
  });

  it("does not repeat the highlighted path in the other path chips", () => {
    const highlighted = "path-highlighted";
    const other = "path-other";

    render(
      <RemediationFactoryTopCutPointsSection
        cutPoints={[baseCutPoint({ collapsedPathIds: [highlighted, other] })]}
        isLoading={false}
        isError={false}
        isFetching={false}
        isSuccess={true}
        refetch={vi.fn()}
        selectedPathId={null}
        onSelectPath={vi.fn()}
        productLine="architecture"
      />,
    );

    const chips = screen.getByTestId("remediation-factory-cut-point-collapsed-chips-cut-1");

    expect(chips).toHaveTextContent(other);
    expect(chips).not.toHaveTextContent(highlighted);
  });
});
