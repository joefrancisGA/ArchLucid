import { describe, expect, it } from "vitest";

import {
  applyDiagramViewPlanToSearch,
  isDiagramViewPlanValid,
} from "@/lib/infra-evidence/apply-diagram-view-plan-to-search";
import type { DiagramViewPlan } from "@/lib/infra-evidence/diagram-view-plan-types";

const basePlan: DiagramViewPlan = {
  mermaidMode: "network",
  resourceGroupName: null,
  seedNodeId: null,
  snapshotId: "22222222-2222-2222-2222-222222222222",
  cloudResourceId: null,
  fitTargetNodeId: null,
  pathFromNodeId: null,
  pathToNodeId: null,
  honestyLabel: "Proposed view — existing diagram modes only",
};

describe("applyDiagramViewPlanToSearch", () => {
  it("preserves a localized resource group and clears the previous view seed", () => {
    const result = applyDiagramViewPlanToSearch("mermaidMode=dependencyNeighborhood&seedNodeId=old-node", {
      ...basePlan,
      mermaidMode: "resourceGroup",
      resourceGroupName: "\u2003Révision-東京\u00a0",
    });

    expect(result.error).toBeNull();
    const query = new URL(result.href, "https://example.invalid").searchParams;
    expect(query.get("mermaidView")).toBe("Révision-東京");
    expect(query.get("seedNodeId")).toBeNull();
  });

  it("builds network mode href and keeps snapshotId", () => {
    const result = applyDiagramViewPlanToSearch("snapshotId=22222222-2222-2222-2222-222222222222", basePlan);

    expect(result.error).toBeNull();
    expect(result.href).toContain("mermaidMode=network");
    expect(result.href).toContain("snapshotId=22222222-2222-2222-2222-222222222222");
  });

  it("writes fitTargetNodeId as seedNodeId for camera focus after Apply this view", () => {
    const result = applyDiagramViewPlanToSearch("snapshotId=22222222-2222-2222-2222-222222222222", {
      ...basePlan,
      mermaidMode: "executive",
      fitTargetNodeId: "payments-api",
    });

    expect(result.error).toBeNull();
    expect(result.href).toContain("seedNodeId=payments-api");
  });

  it("leaves search unchanged for invalid mode", () => {
    const invalidPlan: DiagramViewPlan = {
      ...basePlan,
      mermaidMode: "bogus-mode",
    };

    const result = applyDiagramViewPlanToSearch("snapshotId=snap-1&mermaidMode=executive", invalidPlan);

    expect(result.error).not.toBeNull();
    expect(result.href).toBe("/governance/infrastructure/diagrams?snapshotId=snap-1&mermaidMode=executive");
  });

  it("validates dependency neighborhood requires seed or cloud resource", () => {
    expect(
      isDiagramViewPlanValid({
        ...basePlan,
        mermaidMode: "dependencyNeighborhood",
        seedNodeId: null,
        cloudResourceId: null,
      }),
    ).toBe(false);
  });

  it("accepts case-insensitive diagram modes in view plans", () => {
    expect(
      isDiagramViewPlanValid({
        ...basePlan,
        mermaidMode: "Network",
      }),
    ).toBe(true);

    const result = applyDiagramViewPlanToSearch("snapshotId=22222222-2222-2222-2222-222222222222", {
      ...basePlan,
      mermaidMode: "Network",
    });

    expect(result.error).toBeNull();
    expect(result.href).toContain("mermaidMode=network");
  });
});
