import { renderHook, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { useArchitectureDiagramPanel } from "@/components/architecture/use-architecture-diagram-panel";
import type { ArchitectureDiagramModel } from "@/lib/architecture/architecture-diagram-types";
import { commitHrefIfChanged } from "@/lib/navigation/replace-if-href-changed";

const generateArchitectureDiagramAsyncMock = vi.fn();

vi.mock("next/navigation", () => ({
  usePathname: () => "/architecture/reviews/run-orphan-diag",
  useSearchParams: () => new URLSearchParams("diagId=api"),
}));

vi.mock("@/lib/use-document-dark-mode", () => ({
  useDocumentDarkMode: () => false,
}));

vi.mock("@/lib/navigation/replace-if-href-changed", () => ({
  commitHrefIfChanged: vi.fn(),
  readWindowLocationSearch: () => "?diagId=api",
}));

vi.mock("@/lib/architecture/architecture-diagram-generate", () => ({
  generateArchitectureDiagramAsync: (...args: unknown[]) => generateArchitectureDiagramAsyncMock(...args),
}));

const diagramModel: ArchitectureDiagramModel = {
  nodes: [
    { id: "api", label: "API", kind: "system", removed: false, provenance: "asserted", detail: "" },
  ],
  edges: [],
  skippedUnlabeledEntityCount: 0,
  entitySectionHonestyLines: [],
};

const panelProps = {
  runId: "run-orphan-diag",
  architectureName: "Retail API",
  sourceText: "## Systems and services\n- Retail API\n## Users and stakeholders\n- Store associate\n## Data flows\nStore associate -> Retail API",
  userAssertions: null,
  canEdit: true,
};

describe("useArchitectureDiagramPanel orphan diagId url", () => {
  beforeEach(() => {
    window.localStorage.clear();
    vi.mocked(commitHrefIfChanged).mockClear();
    generateArchitectureDiagramAsyncMock.mockReset();
    generateArchitectureDiagramAsyncMock.mockResolvedValue({
      readiness: { sufficient: true, missingCategories: [] },
      model: diagramModel,
      mermaidSource: 'flowchart TB\n  api["API"]',
      textAlternative: "API",
      contentFingerprint: "fp-initial",
    });
  });

  it("removes diagId from the committed url when diagKind is missing", async () => {
    const { result } = renderHook(() => useArchitectureDiagramPanel(panelProps));

    await waitFor(() => expect(result.current.phase).toBe("ready"));

    const cleanupCall = vi.mocked(commitHrefIfChanged).mock.calls.find(
      ([href]) => typeof href === "string" && !href.includes("diagId="),
    );

    expect(cleanupCall).toBeDefined();
    expect(result.current.selectedElementId).toBeNull();
  });
});
