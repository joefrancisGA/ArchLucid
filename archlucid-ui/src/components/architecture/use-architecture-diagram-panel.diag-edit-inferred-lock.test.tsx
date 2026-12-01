import { renderHook, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { useArchitectureDiagramPanel } from "@/components/architecture/use-architecture-diagram-panel";
import type { ArchitectureDiagramModel } from "@/lib/architecture/architecture-diagram-types";
import { appendArchitectureDiagramVersion } from "@/lib/architecture/architecture-diagram-storage";

const generateArchitectureDiagramAsyncMock = vi.fn();

vi.mock("next/navigation", () => ({
  usePathname: () => "/architecture/reviews/run-inferred-lock",
  useSearchParams: () => new URLSearchParams("diagKind=node&diagId=api&diagEdit=1"),
}));

vi.mock("@/lib/use-document-dark-mode", () => ({
  useDocumentDarkMode: () => false,
}));

vi.mock("@/lib/navigation/replace-if-href-changed", () => ({
  commitHrefIfChanged: vi.fn(),
  readWindowLocationSearch: () => "diagKind=node&diagId=api&diagEdit=1",
}));

vi.mock("@/lib/architecture/architecture-diagram-generate", () => ({
  generateArchitectureDiagramAsync: (...args: unknown[]) => generateArchitectureDiagramAsyncMock(...args),
}));

const diagramModel: ArchitectureDiagramModel = {
  nodes: [{ id: "api", label: "API", kind: "system", removed: false, provenance: "asserted", detail: "" }],
  edges: [],
  skippedUnlabeledEntityCount: 0,
  entitySectionHonestyLines: [],
};

describe("useArchitectureDiagramPanel diagEdit with inferred review lock", () => {
  beforeEach(() => {
    window.localStorage.clear();
    appendArchitectureDiagramVersion({
      runId: "run-inferred-lock",
      contentFingerprint: "fp-user-edit",
      mermaidSource: "flowchart TB\n  api[\"API\"]",
      source: "user-edit",
      label: "Edited diagram",
    });
    generateArchitectureDiagramAsyncMock.mockReset();
    generateArchitectureDiagramAsyncMock.mockResolvedValue({
      readiness: { sufficient: true, missingCategories: [] },
      model: diagramModel,
      mermaidSource: "flowchart TB\n  api[\"API\"]",
      textAlternative: "API",
      contentFingerprint: "fp-user-edit",
    });
  });

  it("does not open the editor on a user-edit version even when diagEdit=1 is present", async () => {
    const { result } = renderHook(() =>
      useArchitectureDiagramPanel({
        runId: "run-inferred-lock",
        architectureName: "A",
        sourceText: "## Systems and services\n- API\n## Users and stakeholders\n- U\n## Data flows\nU -> API",
        userAssertions: null,
        canEdit: true,
      }),
    );

    await waitFor(() => expect(result.current.phase).toBe("ready"));

    expect(result.current.inferredReviewLocked).toBe(true);
    expect(result.current.editorOpen).toBe(false);
  });
});
