import { describe, expect, it } from "vitest";

import { applyArchitectureDiagramPatches } from "@/lib/architecture/apply-architecture-diagram-patches";
import { finalizeArchitectureDiagramPatchesForAccept } from "@/lib/architecture/finalize-architecture-diagram-patches-for-accept";
import type { ArchitectureDiagramModel } from "@/lib/architecture/architecture-diagram-types";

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
  ],
  edges: [],
  trustBoundaryLabels: [],
  skippedUnlabeledEntityCount: 0,
  unmatchedDataFlows: [],
  entitySectionHonestyLines: [],
};

describe("finalizeArchitectureDiagramPatchesForAccept", () => {
  it("marks accepted add-node patches as asserted, not open inferred", () => {
    const patches = finalizeArchitectureDiagramPatchesForAccept([
      {
        kind: "add-node",
        id: "patch-vault",
        label: "Key Vault",
        nodeKind: "system",
        provenance: "inferred",
        accepted: false,
      },
    ]);

    const applied = applyArchitectureDiagramPatches(baseModel, patches);

    expect(applied.model.nodes[1]).toMatchObject({
      provenance: "asserted",
      accepted: true,
      label: "Key Vault",
    });
  });
});