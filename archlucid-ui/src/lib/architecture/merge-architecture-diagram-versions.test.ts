import { describe, expect, it } from "vitest";

import {
  applyIncomingLabelResolutionsToMergedModel,
  mergeArchitectureDiagramVersions,
} from "@/lib/architecture/merge-architecture-diagram-versions";
import type { ArchitectureDiagramModel } from "@/lib/architecture/architecture-diagram-types";

function node(id: string, label: string) {
  return {
    id,
    label,
    kind: "system" as const,
    provenance: "parsed" as const,
    removed: false,
    accepted: true,
    entityFingerprint: id,
  };
}

describe("mergeArchitectureDiagramVersions", () => {
  it("keeps user-only nodes and adds incoming-only as inferred", () => {
    const user: ArchitectureDiagramModel = {
      nodes: [node("u1", "Hand edit")],
      edges: [],
      trustBoundaryLabels: [],
      skippedUnlabeledEntityCount: 0,
      unmatchedDataFlows: [],
      entitySectionHonestyLines: [],
    };

    const incoming: ArchitectureDiagramModel = {
      nodes: [node("n1", "Generated")],
      edges: [],
      trustBoundaryLabels: [],
      skippedUnlabeledEntityCount: 0,
      unmatchedDataFlows: [],
      entitySectionHonestyLines: [],
    };

    const result = mergeArchitectureDiagramVersions({ user, incoming });

    expect(result.merged.nodes.map((entry) => entry.label)).toContain("Hand edit");
    expect(result.merged.nodes.map((entry) => entry.label)).toContain("Generated");
    expect(result.userOnlyNodeIds).toContain("u1");
    expect(result.incomingOnlyNodeIds).toContain("n1");
  });

  it("records label conflicts without silently taking incoming", () => {
    const user: ArchitectureDiagramModel = {
      nodes: [node("shared", "User label")],
      edges: [],
      trustBoundaryLabels: [],
      skippedUnlabeledEntityCount: 0,
      unmatchedDataFlows: [],
      entitySectionHonestyLines: [],
    };

    const incoming: ArchitectureDiagramModel = {
      nodes: [node("shared", "Incoming label")],
      edges: [],
      trustBoundaryLabels: [],
      skippedUnlabeledEntityCount: 0,
      unmatchedDataFlows: [],
      entitySectionHonestyLines: [],
    };

    const result = mergeArchitectureDiagramVersions({ user, incoming });

    expect(result.conflicts).toHaveLength(1);
    expect(result.merged.nodes.find((entry) => entry.id === "shared")?.label).toBe("User label");
  });

  it("can take incoming labels only when the operator explicitly selects conflicts", () => {
    const user: ArchitectureDiagramModel = {
      nodes: [node("shared", "User label")],
      edges: [],
      trustBoundaryLabels: [],
      skippedUnlabeledEntityCount: 0,
      unmatchedDataFlows: [],
      entitySectionHonestyLines: [],
    };

    const incoming: ArchitectureDiagramModel = {
      nodes: [node("shared", "Incoming label")],
      edges: [],
      trustBoundaryLabels: [],
      skippedUnlabeledEntityCount: 0,
      unmatchedDataFlows: [],
      entitySectionHonestyLines: [],
    };

    const result = mergeArchitectureDiagramVersions({ user, incoming });
    const resolved = applyIncomingLabelResolutionsToMergedModel(result.merged, result.conflicts, ["shared"]);

    expect(resolved.nodes.find((entry) => entry.id === "shared")?.label).toBe("Incoming label");
  });
});