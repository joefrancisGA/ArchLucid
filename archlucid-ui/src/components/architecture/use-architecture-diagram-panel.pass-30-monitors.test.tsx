import { act, renderHook, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { useArchitectureDiagramPanel } from "@/components/architecture/use-architecture-diagram-panel";
import type { ArchitectureDiagramModel } from "@/lib/architecture/architecture-diagram-types";
import {
  appendArchitectureDiagramVersion,
  activateArchitectureDiagramVersion,
} from "@/lib/architecture/architecture-diagram-storage";

const generateArchitectureDiagramAsyncMock = vi.fn();

vi.mock("next/navigation", () => ({
  usePathname: () => "/architecture/reviews/run-pass-30",
  useSearchParams: () => new URLSearchParams(""),
}));

vi.mock("@/lib/use-document-dark-mode", () => ({
  useDocumentDarkMode: () => false,
}));

const commitHrefIfChangedMock = vi.fn();

vi.mock("@/lib/navigation/replace-if-href-changed", () => ({
  commitHrefIfChanged: (...args: unknown[]) => commitHrefIfChangedMock(...args),
  readWindowLocationSearch: () => "",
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

describe("useArchitectureDiagramPanel pass-30 monitors", () => {
  let generatedVersionId = "";
  let userEditVersionId = "";

  beforeEach(() => {
    window.localStorage.clear();
    commitHrefIfChangedMock.mockClear();

    const generated = appendArchitectureDiagramVersion({
      runId: "run-pass-30",
      contentFingerprint: "fp-1",
      mermaidSource: 'flowchart TB\n  api["API"]',
      source: "generated",
      label: "Generated",
    });
    generatedVersionId = generated.record.activeVersionId;

    const edited = appendArchitectureDiagramVersion({
      runId: "run-pass-30",
      contentFingerprint: "fp-1",
      mermaidSource: 'flowchart TB\n  api["API"] --> extra["Extra"]',
      source: "user-edit",
      label: "Edited",
    });
    userEditVersionId = edited.record.activeVersionId;
    activateArchitectureDiagramVersion("run-pass-30", generatedVersionId);

    generateArchitectureDiagramAsyncMock.mockReset();
    generateArchitectureDiagramAsyncMock.mockResolvedValue({
      readiness: { sufficient: true, missingCategories: [] },
      model: diagramModel,
      mermaidSource: 'flowchart TB\n  api["API"]',
      textAlternative: "API",
      contentFingerprint: "fp-1",
    });
  });

  it("scrubs diagEdit from the url when the editor closes on a user-edit version", async () => {
    const { result } = renderHook(() =>
      useArchitectureDiagramPanel({
        runId: "run-pass-30",
        architectureName: "A",
        sourceText: "## Systems and services\n- API\n## Users and stakeholders\n- U\n## Data flows\nU -> API",
        userAssertions: null,
        canEdit: true,
      }),
    );

    await waitFor(() => expect(result.current.phase).toBe("ready"));

    await act(async () => {
      result.current.onActivateVersion(userEditVersionId);
    });

    await waitFor(() => expect(result.current.inferredReviewLocked).toBe(true));

    await act(async () => {
      result.current.setEditorOpen(true);
    });

    expect(result.current.editorOpen).toBe(true);

    await act(async () => {
      result.current.setEditorOpen(false);
    });

    expect(result.current.editorOpen).toBe(false);

    const lastCall = commitHrefIfChangedMock.mock.calls.at(-1);
    expect(lastCall).toBeDefined();
    expect(String(lastCall![0])).not.toContain("diagEdit=1");
  });

  it("closes the editor when re-activating a user-edit version while the editor was opened on generated", async () => {
    const { result } = renderHook(() =>
      useArchitectureDiagramPanel({
        runId: "run-pass-30",
        architectureName: "A",
        sourceText: "## Systems and services\n- API\n## Users and stakeholders\n- U\n## Data flows\nU -> API",
        userAssertions: null,
        canEdit: true,
      }),
    );

    await waitFor(() => expect(result.current.phase).toBe("ready"));

    await act(async () => {
      result.current.setEditorOpen(true);
    });

    await act(async () => {
      result.current.onActivateVersion(userEditVersionId);
    });

    await waitFor(() => {
      expect(result.current.inferredReviewLocked).toBe(true);
      expect(result.current.editorOpen).toBe(false);
    });
  });
});
