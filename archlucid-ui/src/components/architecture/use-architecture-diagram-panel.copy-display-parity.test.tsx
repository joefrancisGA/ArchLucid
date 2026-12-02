import { act, renderHook, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { useArchitectureDiagramPanel } from "@/components/architecture/use-architecture-diagram-panel";
import type { ArchitectureDiagramModel } from "@/lib/architecture/architecture-diagram-types";
import { appendArchitectureDiagramVersion } from "@/lib/architecture/architecture-diagram-storage";

const generateArchitectureDiagramAsyncMock = vi.fn();
const writeTextMock = vi.fn().mockResolvedValue(undefined);

vi.mock("next/navigation", () => ({
  usePathname: () => "/architecture/reviews/run-copy-display",
  useSearchParams: () => new URLSearchParams(""),
}));

vi.mock("@/lib/use-document-dark-mode", () => ({
  useDocumentDarkMode: () => false,
}));

vi.mock("@/lib/navigation/replace-if-href-changed", () => ({
  commitHrefIfChanged: vi.fn(),
  readWindowLocationSearch: () => "",
}));

vi.mock("@/lib/architecture/architecture-diagram-generate", () => ({
  generateArchitectureDiagramAsync: (...args: unknown[]) => generateArchitectureDiagramAsyncMock(...args),
}));

const diagramModel: ArchitectureDiagramModel = {
  nodes: [
    { id: "api", label: "SyncedLabel", kind: "system", removed: false, provenance: "asserted", detail: "" },
  ],
  edges: [],
  skippedUnlabeledEntityCount: 0,
  entitySectionHonestyLines: [],
};

describe("useArchitectureDiagramPanel copyMermaid display parity", () => {
  beforeEach(() => {
    window.localStorage.clear();
    writeTextMock.mockClear();
    Object.assign(navigator, { clipboard: { writeText: writeTextMock } });

    appendArchitectureDiagramVersion({
      runId: "run-copy-display",
      contentFingerprint: "fp-shared",
      mermaidSource: 'flowchart TB\n  api["CachedStaleLabel"]',
      source: "generated",
      label: "Cached",
    });

    generateArchitectureDiagramAsyncMock.mockReset();
    generateArchitectureDiagramAsyncMock.mockResolvedValue({
      readiness: { sufficient: true, missingCategories: [] },
      model: diagramModel,
      mermaidSource: 'flowchart TB\n  api["GeneratorSource"]',
      textAlternative: "SyncedLabel",
      contentFingerprint: "fp-shared",
    });
  });

  it("copies the same mermaid the viewer displays when cache mermaid drifts from the live model", async () => {
    const { result } = renderHook(() =>
      useArchitectureDiagramPanel({
        runId: "run-copy-display",
        architectureName: "Retail API",
        sourceText:
          "## Systems and services\n- Retail API\n## Users and stakeholders\n- Store associate\n## Data flows\nStore associate -> Retail API",
        userAssertions: null,
        canEdit: true,
        manifestVersion: 'sealed-manifest-v1',
      }),
    );

    await waitFor(() => expect(result.current.phase).toBe("ready"));
    expect(result.current.liveModelSynced).toBe(true);
    expect(result.current.mermaidSource).toContain("CachedStaleLabel");
    expect(result.current.displayMermaidSource).toContain("SyncedLabel");
    expect(result.current.displayMermaidSource).not.toContain("CachedStaleLabel");

    await act(async () => {
      await result.current.copyMermaid();
    });

    expect(writeTextMock).toHaveBeenCalledTimes(1);
  expect(writeTextMock.mock.calls[0][0]).toContain("SyncedLabel");
    expect(writeTextMock.mock.calls[0][0]).not.toContain("CachedStaleLabel");
  });
});
