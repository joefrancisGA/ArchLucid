import { describe, expect, it } from "vitest";

import {
  findDiagramVisibleShortestPath,
  formatDiagramVisiblePathEdgeKey,
} from "@/lib/infra-evidence/diagram-visible-path-finder";

describe("findDiagramVisibleShortestPath", () => {
  it("follows visible peerings across an owner-shape triple", () => {
    const path = findDiagramVisibleShortestPath(
      ["vnet-a", "vnet-b", "vnet-c"],
      [
        { from: "vnet-a", to: "vnet-b" },
        { from: "vnet-b", to: "vnet-c" },
        { from: "vnet-a", to: "vnet-c", isLayoutOnly: true },
      ],
      "vnet-a",
      "vnet-c",
    );

    expect(path?.nodeIds).toEqual(["vnet-a", "vnet-b", "vnet-c"]);
    expect(path?.edgeKeys).toHaveLength(2);
    expect(path?.edgeKeys).toContain(formatDiagramVisiblePathEdgeKey("vnet-a", "vnet-b"));
    expect(path?.edgeKeys).toContain(formatDiagramVisiblePathEdgeKey("vnet-b", "vnet-c"));
  });

  it("returns null when endpoints are disconnected", () => {
    expect(
      findDiagramVisibleShortestPath(
        ["vnet-a", "vnet-b", "vnet-c"],
        [{ from: "vnet-a", to: "vnet-b" }],
        "vnet-a",
        "vnet-c",
      ),
    ).toBeNull();
  });

  it("returns null when an endpoint is missing", () => {
    expect(
      findDiagramVisibleShortestPath(
        ["vnet-a", "vnet-b"],
        [{ from: "vnet-a", to: "vnet-b" }],
        "vnet-a",
        "missing",
      ),
    ).toBeNull();
  });
});