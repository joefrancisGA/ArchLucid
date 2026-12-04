import { describe, expect, it } from "vitest";

import { buildFindingDiagramSpotlight } from "@/lib/architecture/build-finding-diagram-spotlight";

describe("buildFindingDiagramSpotlight", () => {
  it("uses node-id copy when related ids match", () => {
    const text = buildFindingDiagramSpotlight(
      {
        findingId: "f-1",
        matchedNodeId: "node-a",
        matchedNodeLabel: "Claims API",
        matchKind: "node-id",
      },
      {
        findingId: "f-1",
        title: "Public endpoint exposure",
      },
    );

    expect(text).toContain("Claims API");
    expect(text).toContain("Public endpoint exposure");
    expect(text).not.toContain("package citation");
  });

  it("explicitly labels findings without a stored diagram link", () => {
    const text = buildFindingDiagramSpotlight(
      { findingId: "f-3", matchedNodeId: null, matchedNodeLabel: null, matchKind: "none" },
      { findingId: "f-3", title: "Backup interval not documented" },
    );

    expect(text).toBe("No stored diagram link for this finding. Open the findings tab for the full triage list.");
  });

  it("uses heuristic copy without claiming package citation", () => {
    const text = buildFindingDiagramSpotlight(
      {
        findingId: "f-2",
        matchedNodeId: "node-b",
        matchedNodeLabel: "SQL DB",
        matchKind: "label-heuristic",
      },
      {
        findingId: "f-2",
        title: "Missing private link",
      },
    );

    expect(text).toContain("not a package citation");
    expect(text).not.toContain("This finding cites");
    expect(text).not.toContain("evidence-backed");
  });

  it("appends diagram citation copy when evidenceRefs include diagram:", () => {
    const text = buildFindingDiagramSpotlight(
      {
        findingId: "f-4",
        matchedNodeId: "node-a",
        matchedNodeLabel: "Claims API",
        matchKind: "node-id",
      },
      {
        findingId: "f-4",
        title: "Ingress policy gap",
        wireJson: JSON.stringify({
          relatedNodeIds: ["node-a"],
          evidenceRefs: ["diagram:evidence-mermaid-1:api-gateway"],
        }),
      },
    );

    expect(text).toContain("Cited shape id api-gateway");
    expect(text).not.toContain("evidence-backed");
  });

  it("uses stored-id-not-on-diagram copy without inventing a component", () => {
    const text = buildFindingDiagramSpotlight(
      {
        findingId: "f-5",
        matchedNodeId: null,
        matchedNodeLabel: null,
        matchKind: "none",
        storedDiagramNodeIdNotOnDiagram: true,
      },
      { findingId: "f-5", title: "Orphan node citation" },
    );

    // Avoid brittle exact-copy assertion; verify intent/structure instead.
    expect(text).toContain("Stored diagram node id");
    expect(text).toContain("not on this diagram");
  });
});
