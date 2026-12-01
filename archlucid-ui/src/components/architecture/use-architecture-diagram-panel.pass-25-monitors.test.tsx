import { act, renderHook, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { useArchitectureDiagramPanel } from "@/components/architecture/use-architecture-diagram-panel";
import type { ArchitectureDiagramModel, ArchitectureDiagramNode } from "@/lib/architecture/architecture-diagram-types";

const generateArchitectureDiagramAsyncMock = vi.fn();

vi.mock("next/navigation", () => ({
  usePathname: () => "/architecture/reviews/run-pass-25",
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
    { id: "api", label: "API", kind: "system", removed: false, provenance: "asserted", detail: "" },
    { id: "gateway", label: "Gateway", kind: "system", removed: false, provenance: "asserted", detail: "" },
  ],
  edges: [{ id: "edge-1", fromId: "gateway", toId: "api", label: "", removed: false, provenance: "asserted" }],
  skippedUnlabeledEntityCount: 0,
  entitySectionHonestyLines: [],
};

const generatedMermaid = 'flowchart TB\n  gateway["Gateway"] --> api["API"]';

const panelProps = {
  runId: "run-pass-25",
  architectureName: "Retail API",
  sourceText:
    "## Systems and services\\n- Retail API\\n## Users and stakeholders\\n- Store associate\\n## Data flows\\nStore associate -> Retail API",
  userAssertions: null,
  canEdit: true,
};

describe("useArchitectureDiagramPanel pass-25 monitors", () => {
  beforeEach(() => {
    window.localStorage.clear();
    generateArchitectureDiagramAsyncMock.mockReset();
    generateArchitectureDiagramAsyncMock.mockResolvedValue({
      readiness: { sufficient: true, missingCategories: [] },
      model: diagramModel,
      mermaidSource: generatedMermaid,
      textAlternative: "Gateway -> API",
      contentFingerprint: "fp-initial",
    });
  });

  it("does not run generation when handleNodeOverride is called on a user-edit version", async () => {
    const { result } = renderHook(() => useArchitectureDiagramPanel(panelProps));

    await waitFor(() => expect(result.current.phase).toBe("ready"));
    expect(generateArchitectureDiagramAsyncMock).toHaveBeenCalledTimes(1);

    const edited = `${generatedMermaid}\n  api --> newSvc["New"]`;

    await act(async () => {
      result.current.onSaveMermaid(edited);
    });

    await waitFor(() => expect(result.current.inferredReviewLocked).toBe(true));
    expect(generateArchitectureDiagramAsyncMock).toHaveBeenCalledTimes(2);

    const overrideNodes: readonly ArchitectureDiagramNode[] = diagramModel.nodes.map((node) =>
      node.id === "api" ? { ...node, removed: true } : node,
    );

    await act(async () => {
      result.current.handleNodeOverride(overrideNodes);
    });

    expect(generateArchitectureDiagramAsyncMock).toHaveBeenCalledTimes(2);
  });

  it("activates a regenerated version after force regen from a user-edit snapshot", async () => {
    const { result } = renderHook(() => useArchitectureDiagramPanel(panelProps));

    await waitFor(() => expect(result.current.phase).toBe("ready"));

    const edited = `${generatedMermaid}\n  api --> newSvc["New"]`;

    await act(async () => {
      result.current.onSaveMermaid(edited);
    });

    await waitFor(() => expect(result.current.inferredReviewLocked).toBe(true));

    generateArchitectureDiagramAsyncMock.mockResolvedValueOnce({
      readiness: { sufficient: true, missingCategories: [] },
      model: diagramModel,
      mermaidSource: 'flowchart TB\n  gateway["Gateway"] --> api["API"]\n  api --> svc["SVC"]',
      textAlternative: "Gateway -> API -> SVC",
      contentFingerprint: "fp-regen",
    });

    await act(async () => {
      await result.current.runGeneration(true);
    });

    await waitFor(() => expect(result.current.phase).toBe("ready"));
    expect(result.current.inferredReviewLocked).toBe(false);
    expect(result.current.diagramVersionSource).toBe("regenerated");
    expect(result.current.mermaidSource).toContain('svc["SVC"]');
  });

  it("keeps the saved mermaid in displayMermaidSource while liveModelSynced is false after save", async () => {
    const { result } = renderHook(() => useArchitectureDiagramPanel(panelProps));

    await waitFor(() => expect(result.current.phase).toBe("ready"));

    const edited = `${generatedMermaid}\n  api --> newSvc["EditedOnlyInMermaid"]`;

    await act(async () => {
      result.current.onSaveMermaid(edited);
    });

    await waitFor(() => expect(result.current.inferredReviewLocked).toBe(true));
    expect(result.current.liveModelSynced).toBe(false);
    expect(result.current.displayMermaidSource).toContain("EditedOnlyInMermaid");
    expect(result.current.displayMermaidSource).toBe(result.current.mermaidSource);
  });

  it("bumps versionsCount after save when variant is preview", async () => {
    const { result } = renderHook(() =>
      useArchitectureDiagramPanel({ ...panelProps, variant: "preview" }),
    );

    await waitFor(() => expect(result.current.phase).toBe("ready"));
    const countBefore = result.current.versionsCount;

    await act(async () => {
      result.current.onSaveMermaid(`${generatedMermaid}\n  api --> previewSvc["Preview"]`);
    });

    await waitFor(() => expect(result.current.versionsCount).toBe(countBefore + 1));
    expect(result.current.inferredReviewLocked).toBe(true);
  });

  it("keeps the user-edit version active when runGeneration(false) sees brief fingerprint drift", async () => {
    const { result } = renderHook(() => useArchitectureDiagramPanel(panelProps));

    await waitFor(() => expect(result.current.phase).toBe("ready"));

    const userEditMermaid = `${generatedMermaid}\n  api --> driftSvc["Drift"]`;

    await act(async () => {
      result.current.onSaveMermaid(userEditMermaid);
    });

    await waitFor(() => expect(result.current.inferredReviewLocked).toBe(true));
    const versionsAfterSave = result.current.versionsCount;

    generateArchitectureDiagramAsyncMock.mockResolvedValueOnce({
      readiness: { sufficient: true, missingCategories: [] },
      model: diagramModel,
      mermaidSource: 'flowchart TB\n  gateway["Gateway"] --> api["API"]\n  api --> newGen["NewGen"]',
      textAlternative: "Gateway -> API -> NewGen",
      contentFingerprint: "fp-after-brief-edit",
    });

    await act(async () => {
      await result.current.runGeneration(false);
    });

    await waitFor(() => expect(result.current.phase).toBe("ready"));
    expect(result.current.inferredReviewLocked).toBe(true);
    expect(result.current.diagramVersionSource).toBe("user-edit");
    expect(result.current.versionsCount).toBe(versionsAfterSave);
    expect(result.current.mermaidSource).toContain("driftSvc");
    expect(result.current.mermaidSource).not.toContain("newGen");
  });
});
