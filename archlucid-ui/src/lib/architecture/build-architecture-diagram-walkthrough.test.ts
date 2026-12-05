import { describe, expect, it } from "vitest";

import { buildArchitectureDiagramWalkthrough } from "@/lib/architecture/build-architecture-diagram-walkthrough";
import type { ArchitectureDiagramModel } from "@/lib/architecture/architecture-diagram-types";

const baseNode = {
  kind: "system" as const,
  provenance: "asserted" as const,
  removed: false,
  accepted: true,
  entityFingerprint: "fp",
};

describe("buildArchitectureDiagramWalkthrough", () => {
  it("summarizes active node and edge counts with pending inferred totals", () => {
    const model: ArchitectureDiagramModel = {
      nodes: [
        { id: "a", label: "A", ...baseNode },
        { id: "b", label: "B", ...baseNode, provenance: "inferred", accepted: false },
      ],
      edges: [
        {
          id: "e1",
          sourceId: "a",
          targetId: "b",
          label: "flow",
          provenance: "asserted",
          removed: false,
        },
      ],
      trustBoundaryLabels: [],
      skippedUnlabeledEntityCount: 0,
      unmatchedDataFlows: [],
      entitySectionHonestyLines: [],
    };

    const summary = buildArchitectureDiagramWalkthrough(model);

    expect(summary).toContain("2 components");
    expect(summary).toContain("1 connection");
    expect(summary).toContain("1 inferred element");
  });

  it("returns null when the model was not loaded", () => {
    expect(buildArchitectureDiagramWalkthrough(null)).toBeNull();
  });
});