import { render, screen, waitFor } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

vi.mock("@/lib/runs/run-stored-evidence-file-api", () => ({
  fetchRunStoredEvidenceFileBlob: vi.fn(),
}));

import { FindingInspectDiagramCitationPreviewDialog } from "@/components/findings/FindingInspectDiagramCitationPreviewDialog";
import { STORED_EVIDENCE_DIAGRAM_SOURCE_STORED_EMPTY_COPY } from "@/components/runs/RunStoredEvidenceDiagramPreviewBody";
import { fetchRunStoredEvidenceFileBlob } from "@/lib/runs/run-stored-evidence-file-api";

describe("FindingInspectDiagramCitationPreviewDialog empty content", () => {
  it("shows an explicit empty state when stored diagram text is blank", async () => {
    vi.mocked(fetchRunStoredEvidenceFileBlob).mockResolvedValue({
      blob: new Blob([""], { type: "text/plain" }),
      fileName: "diagram.mmd",
      contentType: "text/plain",
    });

    render(
      <FindingInspectDiagramCitationPreviewDialog
        runId="run-1"
        citation={{ evidenceItemId: "ev-1", shapeOrEdgeId: "node-a" }}
        open
        onOpenChange={() => undefined}
      />,
    );

    expect(await screen.findByTestId("finding-inspect-diagram-citation-preview-empty")).toHaveTextContent(
      STORED_EVIDENCE_DIAGRAM_SOURCE_STORED_EMPTY_COPY,
    );

    await waitFor(() => {
      expect(fetchRunStoredEvidenceFileBlob).toHaveBeenCalledWith("run-1", "ev-1", "inline");
    });
  });
});