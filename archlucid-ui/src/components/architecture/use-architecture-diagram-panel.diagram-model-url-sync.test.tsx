import { renderHook, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { useArchitectureDiagramPanel } from "@/components/architecture/use-architecture-diagram-panel";
import type { ArchitectureDiagramModel } from "@/lib/architecture/architecture-diagram-types";

const generateArchitectureDiagramAsyncMock = vi.fn();

vi.mock("next/navigation", () => ({
  usePathname: () => "/architecture/reviews/run-diag-edit",
  useSearchParams: () => new URLSearchParams("diagKind=node&diagId=api&diagEdit=1"),
}));

vi.mock("@/lib/use-document-dark-mode", () => ({
  useDocumentDarkMode: () => false,
}));

vi.mock("@/lib/navigation/replace-if-href-changed", () => ({
  commitHrefIfChanged: vi.fn(),
  readWindowLocationSearch: () => "?diagKind=node&diagId=api&diagEdit=1",
}));

vi.mock("@/lib/architecture/architecture-diagram-generate", () => ({
  generateArchitectureDiagramAsync: (...args: unknown[]) => generateArchitectureDiagramAsyncMock(...args),
}));

const diagramModel: ArchitectureDiagramModel = {
  nodes: [
    { id: "api", label: "API", kind: "system", removed: false, provenance: "asserted", detail: "" },
    { id: "gateway", label: "Gateway", kind: "system", removed: false, provenance: "asserted", detail: "" },
  ],
  edges: [],
  skippedUnlabeledEntityCount: 0,
  entitySectionHonestyLines: [],
};

const panelProps = {
  runId: "run-diag-edit",
  architectureName: "Retail API",
  sourceText: "## Systems and services\n- Retail API\n## Users and stakeholders\n- Store associate\n## Data flows\nStore associate -> Retail API",
  userAssertions: null,
  canEdit: true,
};

describe("useArchitectureDiagramPanel diagram model url sync", () => {
  beforeEach(() => {
    window.localStorage.clear();
    generateArchitectureDiagramAsyncMock.mockReset();
    generateArchitectureDiagramAsyncMock.mockResolvedValue({
      readiness: { sufficient: true, missingCategories: [] },
      model: diagramModel,
      mermaidSource: 'flowchart TB\n  gateway["Gateway"] --> api["API"]',
      textAlternative: "Gateway -> API",
      contentFingerprint: "fp-initial",
    });
  });

  it("opens the mermaid editor from diagEdit after the structured model finishes loading", async () => {
    const { result } = renderHook(() => useArchitectureDiagramPanel(panelProps));

    await waitFor(() => expect(result.current.phase).toBe("ready"));

    expect(result.current.selectedElementKind).toBe("node");
    expect(result.current.selectedElementId).toBe("api");
    expect(result.current.editorOpen).toBe(true);
  });
});
