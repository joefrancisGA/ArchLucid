import { render, screen } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

const useWorkspaceModeMock = vi.fn();
const useArchitectureDeskDiagramSourcesQueryMock = vi.fn();

vi.mock("@/components/WorkspaceModeProvider", () => ({
  useWorkspaceMode: () => useWorkspaceModeMock(),
}));

vi.mock("@/hooks/use-architecture-desk-diagram-sources-query", () => ({
  useArchitectureDeskDiagramSourcesQuery: (...args: unknown[]) =>
    useArchitectureDeskDiagramSourcesQueryMock(...args),
}));

const useDiagramVisionHostEnabledQueryMock = vi.fn();

vi.mock("@/hooks/use-diagram-vision-host-enabled-query", () => ({
  useDiagramVisionHostEnabledQuery: (...args: unknown[]) => useDiagramVisionHostEnabledQueryMock(...args),
}));

import { ArchitectureIdentityDeskDiagramSourcesStrip } from "@/components/architecture/ArchitectureIdentityDeskDiagramSourcesStrip";

describe("ArchitectureIdentityDeskDiagramSourcesStrip (AS-044)", () => {
  beforeEach(() => {
    useWorkspaceModeMock.mockReturnValue({ isWorkingMode: true });
    useDiagramVisionHostEnabledQueryMock.mockReturnValue({ data: false });
  });

  it("renders nothing outside Working mode", () => {
    useWorkspaceModeMock.mockReturnValue({ isWorkingMode: false });
    useArchitectureDeskDiagramSourcesQueryMock.mockReturnValue({
      isLoading: false,
      isError: false,
      data: { snapshotStored: true, rows: [] },
      refetch: vi.fn(),
      blockedReason: null,
    });

    const { container } = render(
      <ArchitectureIdentityDeskDiagramSourcesStrip latestReviewId="review-1" />,
    );

    expect(container).toBeEmptyDOMElement();
    expect(useArchitectureDeskDiagramSourcesQueryMock).toHaveBeenCalledWith("review-1", { enabled: false });
  });

  it("renders nothing when there is no latest review", () => {
    useArchitectureDeskDiagramSourcesQueryMock.mockReturnValue({
      isLoading: false,
      isError: false,
      data: { snapshotStored: true, rows: [] },
      refetch: vi.fn(),
      blockedReason: null,
    });

    const { container } = render(
      <ArchitectureIdentityDeskDiagramSourcesStrip latestReviewId={null} />,
    );

    expect(container).toBeEmptyDOMElement();
    expect(useArchitectureDeskDiagramSourcesQueryMock).toHaveBeenCalledWith("", { enabled: false });
  });

  it("shows snapshot-not-stored copy when snapshotStored was omitted from the payload", () => {
    useArchitectureDeskDiagramSourcesQueryMock.mockReturnValue({
      isLoading: false,
      isError: false,
      data: { rows: [] },
      refetch: vi.fn(),
      blockedReason: null,
    });

    render(<ArchitectureIdentityDeskDiagramSourcesStrip latestReviewId="review-2" />);

    expect(screen.getByTestId("architecture-identity-desk-diagram-sources-snapshot-not-stored")).toHaveTextContent(
      "Diagram source snapshot was not stored.",
    );
  });

  it("shows snapshot-not-stored copy when context snapshot was omitted (P-03)", () => {
    useArchitectureDeskDiagramSourcesQueryMock.mockReturnValue({
      isLoading: false,
      isError: false,
      data: { snapshotStored: false, rows: [] },
      refetch: vi.fn(),
      blockedReason: null,
    });

    render(<ArchitectureIdentityDeskDiagramSourcesStrip latestReviewId="review-2" />);

    expect(screen.getByTestId("architecture-identity-desk-diagram-sources-snapshot-not-stored")).toHaveTextContent(
      "Diagram source snapshot was not stored.",
    );
  });

  it("shows an honest empty state when the latest review has no diagram sources", () => {
    useArchitectureDeskDiagramSourcesQueryMock.mockReturnValue({
      isLoading: false,
      isError: false,
      data: { snapshotStored: true, rows: [] },
      refetch: vi.fn(),
      blockedReason: null,
    });

    render(<ArchitectureIdentityDeskDiagramSourcesStrip latestReviewId="review-2" />);

    expect(screen.getByTestId("architecture-identity-desk-diagram-sources-empty")).toHaveTextContent(
      "No diagram sources on the latest review.",
    );
  });

  it("lists analyzed and not-extracted diagram sources from the latest review", () => {
    useArchitectureDeskDiagramSourcesQueryMock.mockReturnValue({
      isLoading: false,
      isError: false,
      data: {
        snapshotStored: true,
        rows: [
          {
            sourceKey: "structured:topology.mmd",
            label: "topology.mmd",
            status: "analyzed",
            nodeCount: 2,
          },
          {
            sourceKey: "pixel:legacy.png",
            label: "legacy.png",
            status: "not-extracted",
            nodeCount: null,
            pixelSource: {
              fileName: "legacy.png",
              sourceMimeType: "image/png",
              evidenceItemId: null,
              pendingStoredFileMarker: null,
            },
          },
        ],
      },
      refetch: vi.fn(),
      blockedReason: null,
    });

    render(<ArchitectureIdentityDeskDiagramSourcesStrip latestReviewId="review-2" />);

    expect(screen.getByTestId("architecture-identity-desk-diagram-sources-list")).toHaveTextContent(
      "topology.mmd — Topology analyzed (2 nodes)",
    );
    expect(screen.getByTestId("architecture-identity-desk-diagram-sources-list")).toHaveTextContent(
      "legacy.png — Topology not extracted",
    );
    expect(screen.getByTestId("architecture-desk-diagram-vision-disabled-helper")).toBeInTheDocument();
    expect(screen.queryByTestId("architecture-desk-diagram-vision-interpret-pixel:legacy.png")).not.toBeInTheDocument();
  });

  it("shows Interpret with AI for pixel rows when diagram vision is enabled without auto-POSTing", () => {
    const fetchSpy = vi.spyOn(globalThis, "fetch");

    useArchitectureDeskDiagramSourcesQueryMock.mockReturnValue({
      isLoading: false,
      isError: false,
      data: {
        snapshotStored: true,
        rows: [
          {
            sourceKey: "pixel:legacy.png",
            label: "legacy.png",
            status: "not-extracted",
            nodeCount: null,
            pixelSource: {
              fileName: "legacy.png",
              sourceMimeType: "image/png",
              evidenceItemId: "ev-1",
              pendingStoredFileMarker: null,
            },
          },
        ],
      },
      refetch: vi.fn(),
      blockedReason: null,
    });

    render(
      <ArchitectureIdentityDeskDiagramSourcesStrip latestReviewId="review-2" diagramVisionEnabled />,
    );

    expect(screen.getByTestId("architecture-desk-diagram-vision-interpret-pixel:legacy.png")).toBeInTheDocument();
    expect(fetchSpy).not.toHaveBeenCalled();
    fetchSpy.mockRestore();
  });
});
