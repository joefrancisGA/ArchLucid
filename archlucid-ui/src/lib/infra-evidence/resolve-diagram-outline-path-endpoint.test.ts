import { describe, expect, it } from "vitest";

import { resolveDiagramOutlinePathEndpoint } from "@/lib/infra-evidence/resolve-diagram-outline-path-endpoint";

describe("resolveDiagramOutlinePathEndpoint", () => {
  const outline = {
    nodes: [
      {
        id: "n-a",
        label: "core-vnet",
        resourceType: "Microsoft.Network/virtualNetworks",
        resourceGroup: "rg-net",
        seedNodeId: "seed-a",
      },
      {
        id: "n-b",
        label: "app-vnet",
        resourceType: "Microsoft.Network/virtualNetworks",
        resourceGroup: "rg-apps",
        seedNodeId: "seed-b",
      },
    ],
    edges: [
      {
        from: "n-a",
        to: "n-b",
        label: null,
        source: "observed" as const,
        confidenceBand: "observed" as const,
        provenanceKind: null,
        inferenceSource: null,
        declaredConnectionId: null,
      },
    ],
  };

  it("resolves unique labels and node ids", () => {
    expect(resolveDiagramOutlinePathEndpoint("core-vnet", outline)).toEqual({
      kind: "resolved",
      nodeId: "n-a",
    });
    expect(resolveDiagramOutlinePathEndpoint("n-b", outline)).toEqual({
      kind: "resolved",
      nodeId: "n-b",
    });
  });

  it("returns ambiguous when multiple nodes share a label token", () => {
    expect(
      resolveDiagramOutlinePathEndpoint(
        "shared-vnet",
        {
          nodes: [
            { id: "a", label: "shared-vnet", resourceType: null, resourceGroup: null },
            { id: "b", label: "shared-vnet", resourceType: null, resourceGroup: null },
          ],
          edges: [],
        },
      ).kind,
    ).toBe("ambiguous");
  });
});