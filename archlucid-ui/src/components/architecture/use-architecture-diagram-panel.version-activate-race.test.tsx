import { act, renderHook, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { useArchitectureDiagramPanel } from "@/components/architecture/use-architecture-diagram-panel";
import type { ArchitectureDiagramModel } from "@/lib/architecture/architecture-diagram-types";
import { appendArchitectureDiagramVersion } from "@/lib/architecture/architecture-diagram-storage";

const generateArchitectureDiagramAsyncMock = vi.fn();

vi.mock("next/navigation", () => ({
  usePathname: () => "/architecture/reviews/run-activate-race",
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
  nodes: [{ id: "api", label: "API", kind: "system", removed: false, provenance: "asserted", detail: "" }],
  edges: [],
  skippedUnlabeledEntityCount: 0,
  entitySectionHonestyLines: [],
};

const panelProps = {
  runId: "run-activate-race",
  architectureName: "Retail API",
  sourceText:
    "## Systems and services\n- Retail API\n## Users and stakeholders\n- Store associate\n## Data flows\nStore associate -> Retail API",
  userAssertions: null,
  canEdit: true,
};

describe("useArchitectureDiagramPanel onActivateVersion race", () => {
  let firstVersionId = "";
  let secondVersionId = "";

  beforeEach(() => {
    window.localStorage.clear();

    const first = appendArchitectureDiagramVersion({
      runId: panelProps.runId,
      contentFingerprint: "fp-one",
      mermaidSource: 'flowchart TB\n  v1["VersionOne"]',
      source: "generated",
      label: "V1",
    });
    firstVersionId = first.record.versions[0].versionId;

    const second = appendArchitectureDiagramVersion({
      runId: panelProps.runId,
      contentFingerprint: "fp-two",
      mermaidSource: 'flowchart TB\n  v2["VersionTwo"]',
      source: "user-edit",
      label: "V2",
    });
    secondVersionId = second.record.activeVersionId;

    generateArchitectureDiagramAsyncMock.mockReset();
    generateArchitectureDiagramAsyncMock.mockImplementation(() =>
      new Promise((resolve) => {
        window.setTimeout(
          () =>
            resolve({
              readiness: { sufficient: true, missingCategories: [] },
              model: diagramModel,
              mermaidSource: 'flowchart TB\n  vgen["Generated"]',
              textAlternative: "gen",
              contentFingerprint: "fp-gen",
            }),
          40,
        );
      }),
    );
  });

  it("keeps the latest activated mermaid when an earlier reload finishes later", async () => {
    const { result } = renderHook(() => useArchitectureDiagramPanel(panelProps));

    await waitFor(() => expect(result.current.phase).toBe("ready"));

    let resolveSecond: (() => void) | undefined;
    const secondDeferred = new Promise<void>((resolve) => {
      resolveSecond = resolve;
    });

    let call = 0;
    generateArchitectureDiagramAsyncMock.mockImplementation(() => {
      call += 1;

      if (call === 1) {
        return new Promise((resolve) => {
          window.setTimeout(
            () =>
              resolve({
                readiness: { sufficient: true, missingCategories: [] },
                model: diagramModel,
                mermaidSource: 'flowchart TB\n  slow["Slow"]',
                textAlternative: "slow",
                contentFingerprint: "fp-slow",
              }),
            120,
          );
        });
      }

      return secondDeferred.then(() => ({
        readiness: { sufficient: true, missingCategories: [] },
        model: diagramModel,
        mermaidSource: 'flowchart TB\n  fast["Fast"]',
        textAlternative: "fast",
        contentFingerprint: "fp-fast",
      }));
    });

    await act(async () => {
      result.current.onActivateVersion(firstVersionId);
    });

    await act(async () => {
      result.current.onActivateVersion(secondVersionId);
      resolveSecond?.();
    });

    await waitFor(
      () => {
        expect(result.current.phase).toBe("ready");
        expect(result.current.mermaidSource).toContain("VersionTwo");
      },
      { timeout: 3000 },
    );

    expect(result.current.activeVersionId).toBe(secondVersionId);
    expect(result.current.mermaidSource).not.toContain("VersionOne");
  });
});
