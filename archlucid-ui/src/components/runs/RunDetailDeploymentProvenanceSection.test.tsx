import { render, screen, waitFor } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { RunDetailDeploymentProvenanceSection } from "./RunDetailDeploymentProvenanceSection";

vi.mock("@/lib/fetch-deployment-provenance", () => ({
  fetchDeploymentProvenanceSummary: vi.fn(),
}));

import { fetchDeploymentProvenanceSummary } from "@/lib/fetch-deployment-provenance";

const mockFetch = vi.mocked(fetchDeploymentProvenanceSummary);

describe("RunDetailDeploymentProvenanceSection", () => {
  it("renders graph summary when provenance is present", async () => {
    mockFetch.mockResolvedValue({
      contextSnapshotId: "ctx-1",
      advisoryTerraformInventorySnapshotId: "snap-1",
      graphs: [
        {
          declarationId: "terraform-state-a",
          sourceFormat: "terraform-show-json",
          nodeCount: 4,
          edgeCount: 3,
          lineageGapCount: 1,
          inventoryLinkCount: 2,
          fourRealityDriftCount: 0,
        },
      ],
    });

    render(<RunDetailDeploymentProvenanceSection runId="run-1" />);

    await waitFor(() => {
      expect(screen.getByTestId("run-detail-deployment-provenance-section")).toBeInTheDocument();
    });

    expect(screen.getByTestId("run-detail-deployment-provenance-graph-row")).toHaveTextContent("terraform-state-a");
    expect(screen.getByText(/deployment-provenance.json/i)).toBeInTheDocument();
  });

  it("renders nothing when provenance is absent", async () => {
    mockFetch.mockResolvedValue(null);

    const { container } = render(<RunDetailDeploymentProvenanceSection runId="run-2" />);

    await waitFor(() => {
      expect(mockFetch).toHaveBeenCalled();
    });

    expect(container).toBeEmptyDOMElement();
  });
});