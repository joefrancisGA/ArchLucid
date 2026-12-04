import { describe, expect, it } from "vitest";

import { applyArchitectureDiagramPatches } from "@/lib/architecture/apply-architecture-diagram-patches";
import type { ArchitectureDiagramModel } from "@/lib/architecture/architecture-diagram-types";
import { architectureDiagramModelToMermaid } from "@/lib/architecture/architecture-diagram-mermaid";

const baseModel: ArchitectureDiagramModel = {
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

describe("applyArchitectureDiagramPatches", () => {
  it("adds a node and connect edge", () => {
    const withNode = applyArchitectureDiagramPatches(baseModel, [
      {
        kind: "add-node",
        id: "patch-vault",
        label: "Key Vault",
        nodeKind: "external",
        provenance: "inferred",
        accepted: false,
      },
    ]);

    const withEdge = applyArchitectureDiagramPatches(withNode.model, [
      {
        kind: "add-edge",
        id: "patch-edge-api-vault",
        sourceId: "a",
        targetId: "patch-vault",
        label: "",
        provenance: "inferred",
        accepted: false,
      },
    ]);

    expect(withEdge.model.nodes).toHaveLength(3);
    expect(withEdge.model.edges).toHaveLength(1);

    const mermaid = architectureDiagramModelToMermaid(withEdge.model);

    expect(mermaid).toMatch(/^flowchart /);
  });

  it("skips edge to missing node with warning", () => {
    const result = applyArchitectureDiagramPatches(baseModel, [
      {
        kind: "add-edge",
        id: "bad-edge",
        sourceId: "a",
        targetId: "missing",
        label: "",
        provenance: "inferred",
        accepted: false,
      },
    ]);

    expect(result.model.edges).toHaveLength(0);
    expect(result.warnings.length).toBeGreaterThan(0);
  });
});