import { act, fireEvent, render, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { FindingEvidenceGraph } from "@/components/findings/FindingEvidenceGraph";

const workspaceModeMock = vi.hoisted(() => ({
  mode: "working" as "working" | "guided",
  mounted: true,
  accountSyncState: "synced" as const,
  isWorkingMode: true,
  setAndPersist: vi.fn(),
}));

vi.mock("@/components/WorkspaceModeProvider", () => ({
  useWorkspaceMode: () => workspaceModeMock,
}));

const loadArchitectureGraphViewModelMock = vi.hoisted(() =>
  vi.fn(async () => ({
    ok: true,
    graph: {
      nodes: [{ id: "vm-1", label: "VM", type: "GraphNode", metadata: {} }],
      edges: [],
      nodeCount: 1,
      edgeCount: 0,
    },
    note: null,
  })),
);

vi.mock("@/lib/load-architecture-graph-view-model", () => ({
  loadArchitectureGraphViewModel: loadArchitectureGraphViewModelMock,
}));

describe("FindingEvidenceGraph (LI-15)", () => {
  beforeEach(() => {
    window.history.replaceState(null, "", "/architecture/reviews/run-1");
    workspaceModeMock.mode = "working";
    workspaceModeMock.isWorkingMode = true;
    workspaceModeMock.mounted = true;
  });

  it("defaults Working mode to outline list view", async () => {
    render(<FindingEvidenceGraph runId="run-1" graphNodeIdsExamined={["vm-1"]} />);

    await waitFor(() => {
      expect(screen.getByTestId("finding-evidence-graph-outline")).toBeInTheDocument();
    });
    expect(screen.queryByTestId("finding-evidence-graph-canvas")).toBeNull();
  });

  it("restores explicit surrounding context and graph selections after a remount", async () => {
    const path = "/architecture/reviews/run-1";
    window.history.replaceState(null, "", `${path}?reviewTab=findings#evidence`);
    const first = render(<FindingEvidenceGraph runId="run-1" graphNodeIdsExamined={["vm-1"]} />);
    await screen.findByTestId("finding-evidence-graph-outline");

    fireEvent.click(screen.getByRole("button", { name: "Show surrounding context" }));
    let params = new URLSearchParams(window.location.search);
    expect(params.get("evGraphView")).toBe("context");
    expect(params.has("evPresentation")).toBe(false);

    fireEvent.click(screen.getByRole("button", { name: "Show graph view" }));
    await screen.findByTestId("finding-evidence-graph-canvas");
    params = new URLSearchParams(window.location.search);
    expect(params.get("evPresentation")).toBe("graph");
    expect(params.get("reviewTab")).toBe("findings");
    expect(window.location.hash).toBe("#evidence");
    first.unmount();

    render(<FindingEvidenceGraph runId="run-1" graphNodeIdsExamined={["vm-1"]} />);
    await screen.findByTestId("finding-evidence-graph-canvas");
    expect(screen.getByRole("button", { name: "Show reasoning path only" })).toBeInTheDocument();

    act(() => {
      window.history.replaceState(null, "", path);
      window.dispatchEvent(new PopStateEvent("popstate"));
    });

    await screen.findByTestId("finding-evidence-graph-outline");
    expect(screen.getByRole("button", { name: "Show surrounding context" })).toBeInTheDocument();
  });

  it("does not reset explicit URL choices when the graph loads or workspace mode changes", async () => {
    window.history.replaceState(null, "", "?evGraphView=context&evPresentation=outline");
    const { rerender } = render(<FindingEvidenceGraph runId="run-1" graphNodeIdsExamined={["vm-1"]} />);
    await screen.findByTestId("finding-evidence-graph-outline");
    expect(screen.getByRole("button", { name: "Show reasoning path only" })).toBeInTheDocument();

    workspaceModeMock.mode = "guided";
    workspaceModeMock.isWorkingMode = false;
    rerender(<FindingEvidenceGraph runId="run-1" graphNodeIdsExamined={["vm-1"]} />);
    expect(screen.getByTestId("finding-evidence-graph-outline")).toBeInTheDocument();
  });

  it("labels an empty architecture graph as not stored", async () => {
    workspaceModeMock.mode = "guided";
    workspaceModeMock.isWorkingMode = false;

    loadArchitectureGraphViewModelMock.mockResolvedValueOnce({
      ok: true,
      graph: {
        nodes: [],
        edges: [],
        nodeCount: 0,
        edgeCount: 0,
      },
      note: null,
    });

    render(<FindingEvidenceGraph runId="run-1" graphNodeIdsExamined={["vm-1"]} />);

    await waitFor(() => {
      expect(screen.getByText("No architecture graph nodes stored")).toBeInTheDocument();
    });
  });

  it("defaults Guided mode to graph canvas", async () => {
    workspaceModeMock.mode = "guided";
    workspaceModeMock.isWorkingMode = false;

    render(<FindingEvidenceGraph runId="run-1" graphNodeIdsExamined={["vm-1"]} />);

    await waitFor(() => {
      expect(screen.getByTestId("finding-evidence-graph-canvas")).toBeInTheDocument();
    });
    expect(screen.queryByTestId("finding-evidence-graph-outline")).toBeNull();
  });
});
