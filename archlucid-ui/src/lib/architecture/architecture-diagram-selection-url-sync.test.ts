import { describe, expect, it } from "vitest";

import { resolveArchitectureDiagramSelectionFromUrl } from "@/lib/architecture/architecture-diagram-selection-url-sync";
import type { ArchitectureDiagramModel } from "@/lib/architecture/architecture-diagram-types";

const model: ArchitectureDiagramModel = {
  nodes: [
    { id: "api", label: "API", kind: "system", removed: false, provenance: "asserted", detail: "" },
    { id: "gateway", label: "Gateway", kind: "system", removed: false, provenance: "asserted", detail: "" },
  ],
  edges: [],
  skippedUnlabeledEntityCount: 0,
  entitySectionHonestyLines: [],
};

describe("resolveArchitectureDiagramSelectionFromUrl", () => {
  it("keeps selection when the URL element exists on the model", () => {
    expect(
      resolveArchitectureDiagramSelectionFromUrl(
        { elementKind: "node", elementId: "api", editorOpen: true },
        model,
      ),
    ).toEqual({
      elementKind: "node",
      elementId: "api",
      editorOpen: true,
    });
  });

  it("applies the next committed query when search params change without popstate", () => {
    const first = resolveArchitectureDiagramSelectionFromUrl(
      { elementKind: "node", elementId: "api", editorOpen: false },
      model,
    );
    const second = resolveArchitectureDiagramSelectionFromUrl(
      { elementKind: "node", elementId: "gateway", editorOpen: false },
      model,
    );

    expect(first.elementId).toBe("api");
    expect(second.elementId).toBe("gateway");
  });

  it("hydrates router diagram params when the query disagrees with a lagging committed window", () => {
    expect(
      resolveArchitectureDiagramSelectionFromUrl(
        { elementKind: "node", elementId: "gateway", editorOpen: true },
        model,
      ),
    ).toEqual({
      elementKind: "node",
      elementId: "gateway",
      editorOpen: true,
    });
  });

  it("preserves deep-link selection while the structured model is still loading", () => {
    expect(
      resolveArchitectureDiagramSelectionFromUrl(
        { elementKind: "node", elementId: "api", editorOpen: true },
        null,
      ),
    ).toEqual({
      elementKind: "node",
      elementId: "api",
      editorOpen: false,
    });
  });

  it("clears selection when diagram URL params are removed (popstate)", () => {
    expect(
      resolveArchitectureDiagramSelectionFromUrl(
        { elementKind: null, elementId: null, editorOpen: false },
        model,
      ),
    ).toEqual({
      elementKind: null,
      elementId: null,
      editorOpen: false,
    });
  });

  it("clears selection when the URL references a missing element", () => {
    expect(
      resolveArchitectureDiagramSelectionFromUrl(
        { elementKind: "node", elementId: "missing", editorOpen: false },
        model,
      ),
    ).toEqual({
      elementKind: null,
      elementId: null,
      editorOpen: false,
    });
  });

  it("does not open the Mermaid editor when diagEdit is set without a valid selection", () => {
    expect(
      resolveArchitectureDiagramSelectionFromUrl(
        { elementKind: null, elementId: null, editorOpen: true },
        model,
      ),
    ).toEqual({
      elementKind: null,
      elementId: null,
      editorOpen: false,
    });
  });
});