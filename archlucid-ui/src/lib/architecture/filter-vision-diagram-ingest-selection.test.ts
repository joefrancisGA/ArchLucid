import { describe, expect, it } from "vitest";

import { filterVisionDiagramIngestModel } from "@/lib/architecture/filter-vision-diagram-ingest-selection";

describe("filterVisionDiagramIngestModel (DAU-11)", () => {
  it("keeps only selected nodes and edges that connect them", () => {
    const filtered = filterVisionDiagramIngestModel(
      {
        nodes: [
          { id: "a", label: "A", provenance: "inferred" },
          { id: "b", label: "B", provenance: "inferred" },
          { id: "c", label: "C", provenance: "inferred" },
        ],
        edges: [
          { id: "e1", sourceId: "a", targetId: "b", label: "flow" },
          { id: "e2", sourceId: "b", targetId: "c", label: "flow" },
        ],
      },
      new Set(["a", "b"]),
    );

    expect(filtered.nodes?.map((node) => node.id)).toEqual(["a", "b"]);
    expect(filtered.edges?.map((edge) => edge.id)).toEqual(["e1"]);
    expect(filtered.extractionMethod).toBe("VisionOptIn");
  });
});