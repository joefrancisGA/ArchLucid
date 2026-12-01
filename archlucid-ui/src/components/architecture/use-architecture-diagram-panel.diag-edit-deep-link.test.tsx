import { renderHook, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { useArchitectureDiagramPanel } from "@/components/architecture/use-architecture-diagram-panel";
import type { ArchitectureDiagramModel } from "@/lib/architecture/architecture-diagram-types";

const generateArchitectureDiagramAsyncMock = vi.fn();

vi.mock("next/navigation", () => ({
  usePathname: () => "/architecture/reviews/run-edit",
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

describe("useArchitectureDiagramPanel diagEdit deep link", () => {
  beforeEach(() => {
    window.localStorage.clear();
    generateArchitectureDiagramAsyncMock.mockReset();
    generateArchitectureDiagramAsyncMock.mockResolvedValue({
      readiness: { sufficient: true, missingCategories: [] },
      model: diagramModel,
      mermaidSource: 'flowchart TB\n  api["API"]',
      textAlternative: "API",
      contentFingerprint: "fp",
    });
  });

  it("opens the Mermaid editor when diagEdit=1 is in the URL after the model is ready", async () => {
    const { result } = renderHook(() =>
      useArchitectureDiagramPanel({
        runId: "run-edit",
        architectureName: "A",
        sourceText: "## Systems and services\n- API\n## Users and stakeholders\n- U\n## Data flows\nU -> API",
        userAssertions: null,
        canEdit: true,
      }),
    );

    await waitFor(() => expect(result.current.phase).toBe("ready"));

    expect(result.current.editorOpen).toBe(true);
  });
});
