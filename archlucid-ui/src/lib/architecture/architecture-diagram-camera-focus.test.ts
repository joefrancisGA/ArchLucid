import { describe, expect, it } from "vitest";

import {
  diagramOutlineIncludesFocusResource,
  inventoryDiagramNodeElementMatchesFocusId,
  resolveDiagramCameraFocusNodeIds,
  resolveDiagramCameraFocusNodeIdsFromArchitectureModel,
} from "@/lib/architecture/architecture-diagram-camera-focus";
import type { ArchitectureDiagramModel } from "@/lib/architecture/architecture-diagram-types";

describe("resolveDiagramCameraFocusNodeIds", () => {
  it("returns seed plus one-hop neighbors", () => {
    const focusIds = resolveDiagramCameraFocusNodeIds("b", {
      nodes: [
        { id: "a", label: "A", resourceType: null, resourceGroup: null },
        { id: "b", label: "B", resourceType: null, resourceGroup: null },
        { id: "c", label: "C", resourceType: null, resourceGroup: null },
      ],
      edges: [
        { from: "a", to: "b", label: null, source: "observed", declaredConnectionId: null },
        { from: "b", to: "c", label: null, source: "observed", declaredConnectionId: null },
      ],
    });

    expect(focusIds).toEqual(["b", "a", "c"]);
  });

  it("returns empty set for empty seed", () => {
    expect(resolveDiagramCameraFocusNodeIds("", { nodes: [], edges: [] })).toEqual([]);
  });

  it("matches seed and outline endpoint ids case-insensitively", () => {
    const focusIds = resolveDiagramCameraFocusNodeIds(" B ", {
      nodes: [
        { id: "a", label: "A", resourceType: null, resourceGroup: null },
        { id: "b", label: "B", resourceType: null, resourceGroup: null },
        { id: "c", label: "C", resourceType: null, resourceGroup: null },
      ],
      edges: [
        { from: "a", to: "b", label: null, source: "observed", declaredConnectionId: null },
        { from: "b", to: "c", label: null, source: "observed", declaredConnectionId: null },
      ],
    });

    expect(focusIds).toEqual(["B", "a", "c"]);
  });
});

describe("resolveDiagramCameraFocusNodeIdsFromArchitectureModel", () => {
  const model: ArchitectureDiagramModel = {
    nodes: [
      {
        id: "a",
        label: "A",
        kind: "system",
        provenance: "parsed",
        removed: false,
        accepted: true,
        entityFingerprint: "a",
      },
      {
        id: "b",
        label: "B",
        kind: "system",
        provenance: "parsed",
        removed: false,
        accepted: true,
        entityFingerprint: "b",
      },
      {
        id: "c",
        label: "C",
        kind: "system",
        provenance: "parsed",
        removed: false,
        accepted: true,
        entityFingerprint: "c",
      },
    ],
    edges: [
      {
        id: "e1",
        sourceId: "a",
        targetId: "b",
        label: "flow",
        provenance: "parsed",
        removed: false,
      },
      {
        id: "e2",
        sourceId: "b",
        targetId: "c",
        label: "flow",
        provenance: "parsed",
        removed: false,
      },
    ],
    trustBoundaryLabels: [],
    skippedUnlabeledEntityCount: 0,
    unmatchedDataFlows: [],
    entitySectionHonestyLines: [],
  };

  it("returns seed plus one-hop neighbors from architecture model edges", () => {
    expect(resolveDiagramCameraFocusNodeIdsFromArchitectureModel("b", model)).toEqual(["b", "a", "c"]);
  });

  it("returns empty set for empty seed", () => {
    expect(resolveDiagramCameraFocusNodeIdsFromArchitectureModel("", model)).toEqual([]);
  });
});

describe("diagramOutlineIncludesFocusResource", () => {
  it("matches outline node ids case-insensitively", () => {
    expect(
      diagramOutlineIncludesFocusResource(
        {
          nodes: [{ id: "adf-edw-hi-dev", label: "ADF", resourceType: null, resourceGroup: null }],
          edges: [],
        },
        "/subscriptions/sub/.../factories/ADF-EDW-HI-DEV",
      ),
    ).toBe(true);
  });

  it("returns false when the resource is absent", () => {
    expect(
      diagramOutlineIncludesFocusResource(
        {
          nodes: [{ id: "other", label: "Other", resourceType: null, resourceGroup: null }],
          edges: [],
        },
        "missing",
      ),
    ).toBe(false);
  });

  it("does not match a short bare slug against a longer unrelated node id", () => {
    expect(
      diagramOutlineIncludesFocusResource(
        {
          nodes: [{ id: "apigateway", label: "API Gateway", resourceType: null, resourceGroup: null }],
          edges: [],
        },
        "api",
      ),
    ).toBe(false);
  });
});

describe("inventoryDiagramNodeElementMatchesFocusId", () => {
  it("matches mapped node id tokens", () => {
    const node = document.createElementNS("http://www.w3.org/2000/svg", "g");
    node.setAttribute("id", "flowchart-api-0");
    const title = document.createElementNS("http://www.w3.org/2000/svg", "title");
    title.textContent = "api";
    node.appendChild(title);

    expect(inventoryDiagramNodeElementMatchesFocusId(node, ["api"])).toBe(true);
  });

  it("does not match a short focus slug inside a longer unrelated node id", () => {
    const gateway = document.createElementNS("http://www.w3.org/2000/svg", "g");
    gateway.setAttribute("id", "flowchart-apigateway-0");
    const gatewayTitle = document.createElementNS("http://www.w3.org/2000/svg", "title");
    gatewayTitle.textContent = "API Gateway";
    gateway.appendChild(gatewayTitle);

    expect(inventoryDiagramNodeElementMatchesFocusId(gateway, ["api"])).toBe(false);
  });
});
