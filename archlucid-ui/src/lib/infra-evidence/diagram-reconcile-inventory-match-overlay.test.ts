import { describe, expect, it } from "vitest";

import {
  buildDiagramReconcileOverlayBindings,
  resolveDiagramReconcileInventoryMatchOverlayDefaultEnabled,
} from "@/lib/infra-evidence/diagram-reconcile-inventory-match-overlay";
import type { DiagramInfrastructureCorrespondenceRow } from "@/lib/infra-evidence/infra-evidence-diagram-reconcile-types";
import { resolveDiagramReconcileOverlayStyle } from "@/lib/infra-evidence/diagram-reconcile-overlay";

function row(
  overrides: Partial<DiagramInfrastructureCorrespondenceRow> & Pick<DiagramInfrastructureCorrespondenceRow, "correspondenceId">,
): DiagramInfrastructureCorrespondenceRow {
  return {
    diagramNodeId: null,
    diagramNodeLabel: null,
    cloudResourceId: null,
    azureResourceId: null,
    resourceType: null,
    resourceGroup: null,
    terraformAddress: null,
    confidenceBand: "Confirmed",
    aiRationale: null,
    securityDiscrepancy: false,
    ...overrides,
  };
}

describe("diagram-reconcile-inventory-match-overlay", () => {
  it("defaults overlay on for executive mode and off for full subscription", () => {
    expect(
      resolveDiagramReconcileInventoryMatchOverlayDefaultEnabled({
        mermaidMode: "executive",
        correspondenceIdInUrl: false,
        diagMatchUrlParam: null,
      }),
    ).toBe(true);
    expect(
      resolveDiagramReconcileInventoryMatchOverlayDefaultEnabled({
        mermaidMode: "full",
        correspondenceIdInUrl: false,
        diagMatchUrlParam: null,
      }),
    ).toBe(false);
    expect(
      resolveDiagramReconcileInventoryMatchOverlayDefaultEnabled({
        mermaidMode: "full",
        correspondenceIdInUrl: true,
        diagMatchUrlParam: null,
      }),
    ).toBe(true);
  });

  it("honors explicit diagMatch URL intent", () => {
    expect(
      resolveDiagramReconcileInventoryMatchOverlayDefaultEnabled({
        mermaidMode: "full",
        correspondenceIdInUrl: false,
        diagMatchUrlParam: true,
      }),
    ).toBe(true);
    expect(
      resolveDiagramReconcileInventoryMatchOverlayDefaultEnabled({
        mermaidMode: "executive",
        correspondenceIdInUrl: false,
        diagMatchUrlParam: false,
      }),
    ).toBe(false);
  });

  it("joins correspondence diagramNodeId to outline node ids only when present", () => {
    const bindings = buildDiagramReconcileOverlayBindings(
      [
        row({
          correspondenceId: "c-conflict",
          diagramNodeId: "gateway",
          matchKind: "Conflict",
        }),
        row({
          correspondenceId: "c-missing",
          diagramNodeId: "not-on-diagram",
          matchKind: "Exact",
        }),
      ],
      {
        nodes: [{ id: "gateway", label: "Gateway" }],
        edges: [],
      },
    );

    expect(bindings).toHaveLength(1);
    expect(bindings[0]?.matchKind).toBe("Conflict");
    expect(resolveDiagramReconcileOverlayStyle(bindings[0]?.matchKind ?? "").statusKind).toBe("blocked");
    expect(resolveDiagramReconcileOverlayStyle(bindings[0]?.matchKind ?? "").statusKind).not.toBe("ready");
  });
});