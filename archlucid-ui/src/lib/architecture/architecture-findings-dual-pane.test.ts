import { describe, expect, it } from "vitest";

import {
  ARCHITECTURE_FINDINGS_DUAL_PANE_LAYOUT_MODE_ID,
  ARCHITECTURE_FINDINGS_DUAL_PANE_LINKED_VIEW_TITLE,
  ARCHITECTURE_FINDINGS_DUAL_PANE_TOGGLE_ON_LABEL,
  buildArchitectureFindingsDualPaneDiagramHref,
  buildArchitectureFindingsDualPaneFindingsHref,
  extractEvidenceRefsFromFindingWire,
  extractRelatedNodeIdsFromFindingWire,
  formatLinkedComponentStatus,
  isArchitectureFindingsLinkedLayout,
  resolveArchitectureFindingsDualPaneLayoutMode,
  resolveArchitectureDiagramNodeLabel,
  resolveFindingDiagramSelectionSync,
} from "@/lib/architecture/architecture-findings-dual-pane";

const nodes = [
  { id: "claims_api", label: "Claims API" },
  { id: "queue", label: "Queue" },
  { id: "analyst", label: "Claims analyst" },
] as const;

describe("architecture-findings-dual-pane SoT", () => {
  it("exports linked layout mode id and Show with findings copy", () => {
    expect(ARCHITECTURE_FINDINGS_DUAL_PANE_LAYOUT_MODE_ID).toBe("architecture-findings-linked");
    expect(ARCHITECTURE_FINDINGS_DUAL_PANE_TOGGLE_ON_LABEL).toBe("Show with findings");
    expect(ARCHITECTURE_FINDINGS_DUAL_PANE_LINKED_VIEW_TITLE).toBe("Linked view");
    expect(isArchitectureFindingsLinkedLayout(resolveArchitectureFindingsDualPaneLayoutMode(true))).toBe(
      true,
    );
    expect(isArchitectureFindingsLinkedLayout(resolveArchitectureFindingsDualPaneLayoutMode(false))).toBe(
      false,
    );
  });

  it("extracts related node ids from finding wire JSON", () => {
    const wire = JSON.stringify({
      relatedNodeIds: ["claims_api", " "],
      graphNodeIdsExamined: ["queue"],
      nodeId: "analyst",
    });

    expect(extractRelatedNodeIdsFromFindingWire(wire)).toEqual(["claims_api", "queue", "analyst"]);
    expect(extractRelatedNodeIdsFromFindingWire("{")).toEqual([]);
    expect(extractRelatedNodeIdsFromFindingWire(null)).toEqual([]);
  });

  it("extractEvidenceRefsFromFindingWire reads evidenceRefs and Evidence arrays", () => {
    const wire = JSON.stringify({
      evidenceRefs: ["diagram:ev-1:shape-a", "policy:rule-2"],
      Evidence: ["diagram:ev-2:shape-b"],
    });

    expect(extractEvidenceRefsFromFindingWire(wire)).toEqual([
      "diagram:ev-1:shape-a",
      "policy:rule-2",
      "diagram:ev-2:shape-b",
    ]);
    expect(extractEvidenceRefsFromFindingWire(null)).toEqual([]);
  });

  it("prefers node-id sync when relatedNodeIds match diagram nodes", () => {
    const sync = resolveFindingDiagramSelectionSync(
      {
        findingId: "f-1",
        title: "Something unrelated",
        relatedNodeIds: ["queue"],
      },
      nodes,
    );

    expect(sync).toEqual({
      findingId: "f-1",
      matchedNodeId: "queue",
      matchedNodeLabel: "Queue",
      matchKind: "node-id",
    });
  });

  it("falls back to title/label heuristic when no node id is available", () => {
    const sync = resolveFindingDiagramSelectionSync(
      {
        findingId: "f-2",
        title: "Harden Claims API authentication",
        wireJson: "{}",
      },
      nodes,
    );

    expect(sync.matchKind).toBe("label-heuristic");
    expect(sync.matchedNodeId).toBe("claims_api");
    expect(formatLinkedComponentStatus(sync)).toContain("Title overlap only");
    expect(formatLinkedComponentStatus(sync)).not.toContain("Linked component:");
  });

  it("matches related node ids when the diagram label was not stored", () => {
    const sync = resolveFindingDiagramSelectionSync(
      {
        findingId: "f-blank-label",
        title: "Unrelated title",
        relatedNodeIds: ["unlabeled-node"],
      },
      [{ id: "unlabeled-node", label: "   " }],
    );

    expect(sync.matchKind).toBe("node-id");
    expect(sync.matchedNodeId).toBe("unlabeled-node");
    expect(sync.matchedNodeLabel).toBe("Node label was stored empty.");
    expect(formatLinkedComponentStatus(sync)).toBe("Linked component: Node label was stored empty.");
    expect(resolveArchitectureDiagramNodeLabel("   ")).toBe("Node label was stored empty.");
  });

  it("returns none when nothing matches", () => {
    const sync = resolveFindingDiagramSelectionSync(
      { findingId: "f-3", title: "Unrelated policy gap" },
      nodes,
    );

    expect(sync.matchKind).toBe("none");
    expect(sync.matchedNodeId).toBeNull();
    expect(formatLinkedComponentStatus(sync)).toMatch(/No stored diagram link/);
  });

  it("reports stored node id missing from diagram without title overlap highlight", () => {
    const sync = resolveFindingDiagramSelectionSync(
      {
        findingId: "f-missing",
        title: "Harden Claims API authentication",
        relatedNodeIds: ["missing-node"],
      },
      nodes,
    );

    expect(sync.matchKind).toBe("none");
    expect(sync.matchedNodeId).toBeNull();
    expect(sync.storedDiagramNodeIdNotOnDiagram).toBe(true);
    expect(formatLinkedComponentStatus(sync)).toBe(
      "Stored diagram node id was not on this diagram.",
    );
  });

  it("builds diagram and findings deep links", () => {
    expect(buildArchitectureFindingsDualPaneDiagramHref("run-1")).toContain("reviewTab=architecture");
    expect(buildArchitectureFindingsDualPaneFindingsHref("run-1")).toContain("reviewTab=findings");
  });

  it("uses a later stored node id when the first id is not on the diagram", () => {
    const sync = resolveFindingDiagramSelectionSync(
      {
        findingId: "stored-pointers",
        title: "Claims API name overlap",
        relatedNodeIds: ["retired-node", "queue"],
      },
      nodes,
    );

    expect(sync.matchedNodeId).toBe("queue");
    expect(sync.matchKind).toBe("node-id");
    expect(formatLinkedComponentStatus(sync)).toBe("Linked component: Queue");
  });
});