import { act, renderHook, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { useArchitectureDiagramPanel } from "@/components/architecture/use-architecture-diagram-panel";
import type { ArchitectureDiagramModel } from "@/lib/architecture/architecture-diagram-types";

const generateArchitectureDiagramAsyncMock = vi.fn();

vi.mock("next/navigation", () => ({
  usePathname: () => "/architecture/reviews/run-save-mermaid",
  useSearchParams: () => new URLSearchParams("diagKind=edge&diagId=edge-1"),
}));

vi.mock("@/lib/use-document-dark-mode", () => ({
  useDocumentDarkMode: () => false,
}));

vi.mock("@/lib/navigation/replace-if-href-changed", () => ({
  commitHrefIfChanged: vi.fn(),
  readWindowLocationSearch: () => "?diagKind=edge&diagId=edge-1",
}));

vi.mock("@/lib/architecture/architecture-diagram-generate", () => ({
  generateArchitectureDiagramAsync: (...args: unknown[]) => generateArchitectureDiagramAsyncMock(...args),
}));

const diagramModel: ArchitectureDiagramModel = {
  nodes: [
    { id: "api", label: "API", kind: "system", removed: false, provenance: "asserted", detail: "" },
    { id: "gateway", label: "Gateway", kind: "system", removed: false, provenance: "asserted", detail: "" },
  ],
  edges: [{ id: "edge-1", fromId: "gateway", toId: "api", label: "", removed: false, provenance: "asserted" }],
  skippedUnlabeledEntityCount: 0,
  entitySectionHonestyLines: [],
};

const panelProps = {
  runId: "run-save-mermaid",
  architectureName: "Retail API",
  sourceText: "## Systems and services\\n- Retail API\\n## Users and stakeholders\\n- Store associate\\n## Data flows\\nStore associate -> Retail API",
  userAssertions: null,
  canEdit: true,
};

describe("useArchitectureDiagramPanel onSaveMermaid", () => {
  beforeEach(() => {
    window.localStorage.clear();
    generateArchitectureDiagramAsyncMock.mockReset();
    generateArchitectureDiagramAsyncMock.mockResolvedValue({
      readiness: { sufficient: true, missingCategories: [] },
      model: diagramModel,
      mermaidSource: 'flowchart TB\\n  gateway["Gateway"] --> api["API"]',
      textAlternative: "Gateway -> API",
      contentFingerprint: "fp-initial",
    });
  });

  it("regenerates the structured model after a manual mermaid save", async () => {
    const { result } = renderHook(() => useArchitectureDiagramPanel(panelProps));

    await waitFor(() => expect(result.current.phase).toBe("ready"));
    expect(generateArchitectureDiagramAsyncMock).toHaveBeenCalledTimes(1);

    const edited = 'flowchart TB\\n  gateway["Gateway"] --> api["API"]\\n  api --> newSvc["New"]';

    await act(async () => {
      result.current.onSaveMermaid(edited);
    });

    await waitFor(() => expect(generateArchitectureDiagramAsyncMock).toHaveBeenCalledTimes(2));
  });

  it("keeps the user-edit version active after save when generation fingerprint disagrees", async () => {
    const { result } = renderHook(() => useArchitectureDiagramPanel(panelProps));

    await waitFor(() => expect(result.current.phase).toBe("ready"));
    const versionsBeforeSave = result.current.versionsCount;

    const edited = 'flowchart TB\n  gateway["Gateway"] --> api["API"]\n  api --> newSvc["New"]';

    await act(async () => {
      result.current.onSaveMermaid(edited);
    });

    await waitFor(() => expect(result.current.inferredReviewLocked).toBe(true));
    expect(result.current.diagramVersionSource).toBe("user-edit");
    expect(result.current.versionsCount).toBe(versionsBeforeSave + 1);
  });
});
