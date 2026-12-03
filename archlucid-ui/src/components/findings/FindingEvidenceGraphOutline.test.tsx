import { render, screen, within } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { FindingEvidenceGraphOutline } from "@/components/findings/FindingEvidenceGraphOutline";
import type { GraphViewModel } from "@/types/graph";

const graph: GraphViewModel = {
  nodeCount: 2,
  edgeCount: 1,
  nodes: [
    { id: "n1", label: "API", type: "Service" },
    { id: "n2", label: "Database", type: "Datastore" },
  ],
  edges: [{ id: "e1", source: "n1", target: "n2", type: "reads", label: "reads" }],
};

describe("FindingEvidenceGraphOutline", () => {
  it.each(["n1", "N1"])("marks only the examined row Yes for node ID %s", (id) => {
    render(<FindingEvidenceGraphOutline graph={graph} graphNodeIdsExamined={[id]} />);

    const table = within(screen.getByRole("table"));
    expect(table.getByRole("columnheader", { name: "Examined" })).toBeInTheDocument();
    const api = within(table.getByRole("row", { name: /^API\b/ }));
    const database = within(table.getByRole("row", { name: /^Database\b/ }));
    expect(api.getByRole("cell", { name: "Yes", exact: true })).toBeInTheDocument();
    expect(database.getByRole("cell", { name: "No", exact: true })).toBeInTheDocument();
  });

  it("labels empty graph node list explicitly", () => {
    const emptyGraph: GraphViewModel = {
      nodeCount: 0,
      edgeCount: 0,
      nodes: [],
      edges: [],
    };
    const view = render(<FindingEvidenceGraphOutline graph={emptyGraph} graphNodeIdsExamined={[]} />);

    expect(view.getByText("Graph nodes were not stored.")).toBeTruthy();
  });

  it("labels stored empty node name and type", () => {
    const emptyLabels: GraphViewModel = {
      nodeCount: 1,
      edgeCount: 0,
      nodes: [{ id: "n1", label: "", type: "" }],
      edges: [],
    };
    const view = render(<FindingEvidenceGraphOutline graph={emptyLabels} graphNodeIdsExamined={[]} />);

    expect(view.getByText("Node name was stored empty.")).toBeTruthy();
    expect(view.getByText("Node type was stored empty.")).toBeTruthy();
  });
});
