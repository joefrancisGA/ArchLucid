import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { ArchitectureDiagramVisionInterpretDialog } from "@/components/architecture/ArchitectureDiagramVisionInterpretDialog";
import { ARCHITECTURE_DIAGRAM_VISION_ACCEPT_SELECTED } from "@/lib/architecture/architecture-diagram-copy";
import { VISION_DIAGRAM_HONESTY_LABEL } from "@/lib/architecture/architecture-diagram-vision-ingest-api";

const postArchitectureDiagramVisionIngestMock = vi.fn();
const ingestArchitectureDiagramMock = vi.fn();

vi.mock("@/lib/architecture/architecture-diagram-vision-ingest-api", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/lib/architecture/architecture-diagram-vision-ingest-api")>();

  return {
    ...actual,
    postArchitectureDiagramVisionIngest: (...args: unknown[]) => postArchitectureDiagramVisionIngestMock(...args),
  };
});

vi.mock("@/lib/infra-evidence/infra-evidence-diagram-reconcile-api", () => ({
  ingestArchitectureDiagram: (...args: unknown[]) => ingestArchitectureDiagramMock(...args),
}));

const pixelSource = {
  fileName: "legacy.png",
  sourceMimeType: "image/png",
  evidenceItemId: "ev-1",
  pendingStoredFileMarker: null,
};

describe("ArchitectureDiagramVisionInterpretDialog (DAU-11)", () => {
  beforeEach(() => {
    postArchitectureDiagramVisionIngestMock.mockReset();
    ingestArchitectureDiagramMock.mockReset().mockResolvedValue(undefined);

    vi.spyOn(globalThis, "fetch").mockResolvedValue({
      ok: true,
      blob: async () => new Blob([new Uint8Array([137, 80, 78, 71])], { type: "image/png" }),
    } as Response);

    postArchitectureDiagramVisionIngestMock.mockResolvedValue({
      interpretationHonestyLabel: VISION_DIAGRAM_HONESTY_LABEL,
      model: {
        extractionMethod: "VisionAi",
        nodes: [
          { id: "node_a", label: "A", removed: false },
          { id: "node_b", label: "B", removed: false },
        ],
        edges: [{ id: "edge_ab", sourceId: "node_a", targetId: "node_b", removed: false }],
      },
    });
  });

  it("does not POST until the operator runs interpret and only ingests selected node ids", async () => {
    render(
      <ArchitectureDiagramVisionInterpretDialog
        open
        runId="11111111-1111-1111-1111-111111111111"
        pixelSource={pixelSource}
        onOpenChange={vi.fn()}
      />,
    );

    expect(screen.getByTestId("architecture-diagram-vision-honesty-label")).toHaveTextContent(
      VISION_DIAGRAM_HONESTY_LABEL,
    );
    expect(postArchitectureDiagramVisionIngestMock).not.toHaveBeenCalled();

    fireEvent.click(screen.getByTestId("architecture-diagram-vision-run-interpret"));

    await waitFor(() => expect(postArchitectureDiagramVisionIngestMock).toHaveBeenCalledTimes(1));

    const acceptButton = screen.getByRole("button", { name: ARCHITECTURE_DIAGRAM_VISION_ACCEPT_SELECTED });

    expect(acceptButton).toBeDisabled();

    fireEvent.click(screen.getByTestId("architecture-diagram-vision-select-node_a"));
    expect(acceptButton).not.toBeDisabled();

    fireEvent.click(acceptButton);

    await waitFor(() => expect(ingestArchitectureDiagramMock).toHaveBeenCalledTimes(1));

    const ingestPayload = ingestArchitectureDiagramMock.mock.calls[0]?.[1] as {
      sources: { content: string }[];
    };
    const parsed = JSON.parse(ingestPayload.sources[0]?.content ?? "{}") as {
      extractionMethod?: string;
      nodes?: { id?: string }[];
    };

    expect(parsed.extractionMethod).toBe("VisionOptIn");
    expect(parsed.nodes?.map((node) => node.id)).toEqual(["node_a"]);
  });
});