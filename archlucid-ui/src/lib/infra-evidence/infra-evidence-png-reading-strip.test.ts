import { describe, expect, it } from "vitest";

import { PARTIAL_INVENTORY_EVIDENCE_NOTICE } from "@/lib/analysis-coverage";
import {
  buildInfraEvidencePngReadingStripLines, buildInfraMermaidExportLegendCommentLines,
} from "@/lib/infra-evidence/infra-evidence-png-reading-strip";

describe("infra-evidence-png-reading-strip", () => {
  it("preserves partial-capture limits in both downloads even without warnings or an outline", () => {
    expect(buildInfraEvidencePngReadingStripLines({
      mode: "full", outline: null, completenessWarnings: [], partialCapture: true,
    })).toContain(PARTIAL_INVENTORY_EVIDENCE_NOTICE);
    expect(buildInfraMermaidExportLegendCommentLines(null, true)).toEqual([`%% ${PARTIAL_INVENTORY_EVIDENCE_NOTICE}`]);
    expect(buildInfraMermaidExportLegendCommentLines(null, false)).toEqual([]);
  });
  it("labels omitted completeness warnings on the PNG strip", () => {
    const lines = buildInfraEvidencePngReadingStripLines({
      mode: "full",
      outline: null,
      completenessWarnings: undefined,
    });

    expect(lines.some((line) => line.includes("Completeness warnings were not stored"))).toBe(true);
  });

  it("names graphviz PNG raster and missing layout engine (P-01)", () => {
    const graphviz = buildInfraEvidencePngReadingStripLines({
      mode: "full",
      outline: { nodes: [], edges: [] },
      completenessWarnings: [],
      layoutEngine: "graphviz-fdp",
      pngRasterSource: "server-graphviz",
    });

    expect(graphviz[0]).toContain("redrawn with Graphviz");
    expect(graphviz[0]).toContain("graphviz-fdp");

    const missingEngine = buildInfraEvidencePngReadingStripLines({
      mode: "full",
      outline: { nodes: [], edges: [] },
      completenessWarnings: [],
      layoutEngine: null,
    });

    expect(missingEngine[0]).toBe("Layout engine was not stored.");
  });

  it("includes the data-flow job and applicable stroke rows", () => {
    const lines = buildInfraEvidencePngReadingStripLines({
      mode: "dataFlow",
      outline: {
        nodes: [],
        edges: [
          {
            from: "app",
            to: "sql",
            label: "May access",
            source: "probable",
            confidenceBand: "probable",
            provenanceKind: "DerivedFact",
            inferenceSource: "inventory-app-authorized-access",
            declaredConnectionId: null,
          },
        ],
      },
      completenessWarnings: [],
    });

    expect(lines).toContain("This diagram shows what may connect. It is not observed traffic.");
    expect(lines).toContain("Dashed — probable authorization or declared wiring (RBAC / ADF; not runtime traffic)");
  });

  it("omits the data-flow job from network exports", () => {
    const lines = buildInfraEvidencePngReadingStripLines({
      mode: "network",
      outline: { nodes: [], edges: [] },
      completenessWarnings: [],
    });

    expect(lines).not.toContain("This diagram shows what may connect. It is not observed traffic.");
    expect(lines).not.toContain("Diagram outline was not stored.");
  });

  it("labels null outline and mode without treating empty edges as missing (P-08–P-09)", () => {
    const nullOutline = buildInfraEvidencePngReadingStripLines({
      mode: "dataFlow",
      outline: null,
      completenessWarnings: [],
    });
    expect(nullOutline).toContain("Diagram outline was not stored.");
    expect(nullOutline).toContain("This diagram shows what may connect. It is not observed traffic.");

    const emptyEdges = buildInfraEvidencePngReadingStripLines({
      mode: "",
      outline: { nodes: [], edges: [] },
      completenessWarnings: [],
    });
    expect(emptyEdges).not.toContain("Diagram outline was not stored.");
    expect(emptyEdges).toContain("Diagram mode was stored empty.");

    const nullMode = buildInfraEvidencePngReadingStripLines({
      mode: null,
      outline: { nodes: [], edges: [] },
      completenessWarnings: [],
    });
    expect(nullMode).toContain("Diagram mode was not stored.");

    const unknownMode = buildInfraEvidencePngReadingStripLines({
      mode: "inventory",
      outline: { nodes: [], edges: [] },
      completenessWarnings: [],
    });
    expect(unknownMode).toContain(
      "Diagram mode was stored as inventory. It is not one of the labeled inventory modes.",
    );
  });

  it("includes a warning count and bounded human-readable warning titles", () => {
    const lines = buildInfraEvidencePngReadingStripLines({
      mode: "executive",
      outline: null,
      completenessWarnings: [
        "app-settings-not-collected-hosted-get-only",
        "rbac-scope-too-broad:/subscriptions/sub",
      ],
    });

    expect(lines).toContain("Inventory completeness warnings (2). Connection lines may be missing.");
    expect(lines).toContain("Warning: App setting hostnames not collected on hosted pull");
    expect(lines.join("\n")).not.toContain("/subscriptions/sub");
  });

  it("does not claim observed inventory for edges without ObservedFact provenance (P-01)", () => {
    const lines = buildInfraEvidencePngReadingStripLines({
      mode: "network",
      outline: {
        nodes: [],
        edges: [
          {
            from: "a",
            to: "b",
            label: "connects",
            source: "observed",
            confidenceBand: "observed",
            provenanceKind: "NotAFact",
            inferenceSource: null,
            declaredConnectionId: null,
          },
        ],
      },
      completenessWarnings: [],
    });

    expect(lines).not.toContain("Solid — observed in Azure inventory");
  });

  it("adds configuration relationship note when static site backend edges exist (P-05)", () => {
    const lines = buildInfraEvidencePngReadingStripLines({
      mode: "network",
      outline: {
        nodes: [],
        edges: [
          {
            from: "site",
            to: "api",
            label: "Linked backend",
            source: "observed",
            confidenceBand: "observed",
            provenanceKind: "ObservedFact",
            inferenceSource: "inventory-static-site-backend",
            declaredConnectionId: null,
          },
        ],
      },
      completenessWarnings: [],
    });

    expect(lines).toContain(
      "Linked backends, capacity assignments, and diagnostic settings on this diagram are configuration. They are not observed traffic.",
    );
  });

  it("adds data-architecture and inventory-structure mode sentences (P-06)", () => {
    const dataArchitecture = buildInfraEvidencePngReadingStripLines({
      mode: "dataArchitecture",
      outline: { nodes: [], edges: [] },
      completenessWarnings: [],
    });
    const network = buildInfraEvidencePngReadingStripLines({
      mode: "network",
      outline: { nodes: [], edges: [] },
      completenessWarnings: [],
    });

    expect(dataArchitecture).toContain("Inventory of data platforms in this snapshot. Not a data-flow diagram.");
    expect(network).toContain("This diagram shows network placement in inventory. It does not prove reachability.");
    expect(network).not.toContain("This diagram shows what may connect.");
  });

  it("adds snapshot and scope lines for PNG exports (P-08–P-09)", () => {
    const lines = buildInfraEvidencePngReadingStripLines({
      mode: "network",
      outline: { nodes: [], edges: [] },
      completenessWarnings: [],
      snapshotLabel: "Contoso Production · 9/10/2026, 09:45 EDT",
      resourceGroupScopeName: "rg-network",
      dependencyNeighborhoodSeedId: "",
    });

    expect(lines[0]).toBe("Snapshot: Contoso Production · 9/10/2026, 09:45 EDT");
    expect(lines).toContain("Scope: resource group rg-network.");
    expect(lines).toContain("Dependency neighborhood starting resource was not stored.");
  });

  it("labels dependency neighborhood scope without depends-on wording", () => {
    const lines = buildInfraEvidencePngReadingStripLines({
      mode: "dependencyNeighborhood",
      outline: { nodes: [], edges: [] },
      completenessWarnings: [],
      dependencyNeighborhoodSeedId: "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Network/applicationGateways/app-gateway",
      dependencyNeighborhoodSeedDisplayName: "app-gateway",
    });

    expect(lines).toContain("Scope: neighbors of app-gateway on cited lines.");
    expect(lines.join("\n")).not.toMatch(/depends on|dependency neighborhood from/i);
  });

  it("labels a missing snapshot line without inventing a capture time", () => {
    const lines = buildInfraEvidencePngReadingStripLines({
      mode: "network",
      outline: { nodes: [], edges: [] },
      completenessWarnings: [],
      snapshotLabel: "   ",
    });

    expect(lines[0]).toBe("Snapshot label was not stored.");
  });

  it("does not claim that a data-flow line was observed traffic", () => {
    const lines = buildInfraEvidencePngReadingStripLines({
      mode: "dataFlow",
      outline: { nodes: [], edges: [] },
      completenessWarnings: [],
    });

    expect(lines.join("\n")).not.toContain("Observed traffic occurred");
  });

  it("calls out executive overflow stripping and private endpoint traffic hedge on PNG strip", () => {
    const executive = buildInfraEvidencePngReadingStripLines({
      mode: "executive",
      outline: { nodes: [], edges: [] },
      completenessWarnings: [],
      executiveOverflowStripped: true,
      includePrivateEndpointNodes: true,
    });

    const joined = executive.join("\n");
    expect(joined).toContain("Executive overflow rollups");
    expect(joined).toContain("not observed traffic");
  });
});
