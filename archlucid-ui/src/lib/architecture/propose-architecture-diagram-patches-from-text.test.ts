import { describe, expect, it } from "vitest";

import type { ArchitectureDiagramModel } from "@/lib/architecture/architecture-diagram-types";
import { proposeArchitectureDiagramPatchesFromText } from "@/lib/architecture/propose-architecture-diagram-patches-from-text";

const model: ArchitectureDiagramModel = {
  nodes: [
    {
      id: "a",
      label: "API",
      kind: "system",
      provenance: "parsed",
      removed: false,
      accepted: true,
      entityFingerprint: "api",
    },
    {
      id: "b",
      label: "Database",
      kind: "system",
      provenance: "parsed",
      removed: false,
      accepted: true,
      entityFingerprint: "db",
    },
  ],
  edges: [],
  trustBoundaryLabels: [],
  skippedUnlabeledEntityCount: 0,
  unmatchedDataFlows: [],
  entitySectionHonestyLines: [],
};

describe("proposeArchitectureDiagramPatchesFromText", () => {
  it("ignores mermaid fences instead of storing raw LLM output", () => {
    const result = proposeArchitectureDiagramPatchesFromText(
      "```mermaid\nflowchart LR\n  A-->B\n```",
      model,
    );

    expect(result.patches).toHaveLength(0);
    expect(result.warnings.join(" ")).toMatch(/source of truth/i);
  });

  it("maps connect A to B when labels exist", () => {
    const result = proposeArchitectureDiagramPatchesFromText("connect API to Database", model);

    expect(result.patches).toHaveLength(1);
    expect(result.patches[0]?.kind).toBe("add-edge");
  });

  it("returns empty patches for unknown connect targets", () => {
    const result = proposeArchitectureDiagramPatchesFromText("connect API to Vault", model);

    expect(result.patches).toHaveLength(0);
  });

  it("proposes add-node and edge for add … and connect it to …", () => {
    const result = proposeArchitectureDiagramPatchesFromText(
      "add a Key Vault and connect it to the API",
      model,
    );

    expect(result.patches).toHaveLength(2);
    expect(result.patches[0]?.kind).toBe("add-node");
    expect(result.patches[1]?.kind).toBe("add-edge");
    expect(result.patches[1]).toMatchObject({ sourceId: expect.stringMatching(/^patch-/), targetId: "a" });
  });
});