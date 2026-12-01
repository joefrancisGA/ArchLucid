import { act, renderHook, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { useArchitectureDiagramPanel } from "@/components/architecture/use-architecture-diagram-panel";
import type { ArchitectureDiagramModel } from "@/lib/architecture/architecture-diagram-types";
import {
  activateArchitectureDiagramVersion,
  appendArchitectureDiagramVersion,
} from "@/lib/architecture/architecture-diagram-storage";

const generateArchitectureDiagramAsyncMock = vi.fn();

vi.mock("next/navigation", () => ({
  usePathname: () => "/architecture/reviews/run-version-switch",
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

const mermaid = 'flowchart TB\n  api["API"]';

describe("useArchitectureDiagramPanel version switch editor", () => {
  let generatedVersionId = "";
  let userEditVersionId = "";

  beforeEach(() => {
    window.localStorage.clear();
    const generated = appendArchitectureDiagramVersion({
      runId: "run-version-switch",
      contentFingerprint: "fp-generated",
      mermaidSource: mermaid,
      source: "generated",
      label: "Generated",
    });
    generatedVersionId = generated.record.activeVersionId;
    const edited = appendArchitectureDiagramVersion({
      runId: "run-version-switch",
      contentFingerprint: "fp-edited",
      mermaidSource: mermaid,
      source: "user-edit",
      label: "Edited",
    });
    userEditVersionId = edited.record.activeVersionId;
    activateArchitectureDiagramVersion("run-version-switch", generatedVersionId);

    generateArchitectureDiagramAsyncMock.mockReset();
    generateArchitectureDiagramAsyncMock.mockResolvedValue({
      readiness: { sufficient: true, missingCategories: [] },
      model: diagramModel,
      mermaidSource: mermaid,
      textAlternative: "API",
      contentFingerprint: "fp-generated",
    });
  });

  it("closes the editor when activating a user-edit version while diagEdit remains in the url", async () => {
    const { result } = renderHook(() =>
      useArchitectureDiagramPanel({
        runId: "run-version-switch",
        architectureName: "A",
        sourceText: "## Systems and services\n- API\n## Users and stakeholders\n- U\n## Data flows\nU -> API",
        userAssertions: null,
        canEdit: true,
      }),
    );

    await waitFor(() => expect(result.current.phase).toBe("ready"));
    expect(result.current.editorOpen).toBe(true);

    await act(async () => {
      result.current.onActivateVersion(userEditVersionId);
    });

    await waitFor(() => expect(result.current.inferredReviewLocked).toBe(true));
    expect(result.current.editorOpen).toBe(false);
  });
});
