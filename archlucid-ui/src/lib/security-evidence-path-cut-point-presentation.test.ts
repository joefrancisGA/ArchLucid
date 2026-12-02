import { describe, expect, it } from "vitest";

import {
  formatCutPointExplanationSummary,
  formatSecurityEvidencePathCutPointExplanationSummaryDisplay,
  formatCutPointHeadline,
  formatSecurityEvidenceCutPointResourceNameLabel,
  formatSecurityEvidenceCutPointToNodeResourceLabel,
  formatSecurityEvidencePathCutOrderDisplay,
  formatSecurityEvidencePathCutOrderPrefix,
  SECURITY_EVIDENCE_PATH_CUT_ORDER_NOT_STORED,
  formatSecurityEvidencePathCutEndpointSuffix,
  SECURITY_EVIDENCE_PATH_CUT_ENDPOINT_PAIR_NOT_STORED,
  SECURITY_EVIDENCE_PATH_CUT_SOURCE_ENDPOINT_NOT_STORED,
} from "@/lib/security-evidence-path-cut-point-presentation";
import type { SecurityEvidencePathCutPoint } from "@/lib/security-evidence-path-types";
import { SECURITY_EVIDENCE_PATH_NODE_NAME_NOT_STORED } from "@/lib/security-evidence-path-types";

describe("formatSecurityEvidencePathCutOrderDisplay", () => {
  it("names stored cut orders and punctuates omission copy", () => {
    expect(formatSecurityEvidencePathCutOrderDisplay(2)).toBe("2");
    expect(formatSecurityEvidencePathCutOrderDisplay(null)).toBe(SECURITY_EVIDENCE_PATH_CUT_ORDER_NOT_STORED);
    expect(formatSecurityEvidencePathCutOrderPrefix(3)).toBe("#3");
    expect(formatSecurityEvidencePathCutOrderPrefix(null)).toBe(SECURITY_EVIDENCE_PATH_CUT_ORDER_NOT_STORED);
  });
});

describe("formatSecurityEvidenceCutPointResourceNameLabel", () => {
  it("reads the removed node from the source field on resource cuts", () => {
    expect(
      formatSecurityEvidenceCutPointResourceNameLabel({
        cutKind: "Node",
        fromNodeLabel: "mi-worker",
        toNodeLabel: null,
      }),
    ).toBe("mi-worker");
    expect(
      formatSecurityEvidenceCutPointResourceNameLabel({
        cutKind: "Resource cut",
        fromNodeLabel: "Hop source was not stored",
        toNodeLabel: null,
      }),
    ).toBe("");

  });

  it("falls back to the source short name on relationship cuts when the destination is omission copy", () => {
    expect(
      formatSecurityEvidenceCutPointResourceNameLabel({
        cutKind: "Edge",
        fromNodeLabel: "vm-a",
        toNodeLabel: "Hop destination was not stored",
      }),
    ).toBe("vm-a");
  });

  it("withholds resource name rows when only stored-field omission copy resolves", () => {
    expect(
      formatSecurityEvidenceCutPointResourceNameLabel({
        cutKind: "Node",
        fromNodeLabel: "Source endpoint was not stored",
        toNodeLabel: null,
      }),
    ).toBe("");
  });

  it("keeps destination naming on relationship cuts", () => {
    expect(
      formatSecurityEvidenceCutPointResourceNameLabel({
        cutKind: "Edge",
        fromNodeLabel: "vm-a",
        toNodeLabel: "storage-account",
      }),
    ).toBe("storage-account");
  });
});

describe("formatSecurityEvidenceCutPointToNodeResourceLabel", () => {
  it("humanizes hop-table omission copy on the destination resource label", () => {
    expect(formatSecurityEvidenceCutPointToNodeResourceLabel("Hop destination was not stored")).toBe(
      "Destination endpoint was not stored.",
    );
    expect(formatSecurityEvidenceCutPointToNodeResourceLabel("Endpoint was stored empty")).toBe(
      "Destination endpoint was stored empty.",
    );
    expect(formatSecurityEvidenceCutPointToNodeResourceLabel("storage-account")).toBe("storage-account");
  });
});

describe("formatSecurityEvidencePathCutEndpointSuffix", () => {
  it("renders a trimmed from→to pair", () => {
    expect(formatSecurityEvidencePathCutEndpointSuffix("  src ", " dst ")).toBe(" · src → dst");
  });

  it("normalizes persisted source-endpoint omission copy without a period", () => {
    expect(
      formatSecurityEvidencePathCutEndpointSuffix("Source endpoint was not stored", "storage"),
    ).toBe(` · ${SECURITY_EVIDENCE_PATH_CUT_SOURCE_ENDPOINT_NOT_STORED} → storage`);
  });

  it("normalizes stored-empty honesty on cut endpoint labels", () => {
    expect(
      formatSecurityEvidencePathCutEndpointSuffix(
        "Source endpoint was stored empty",
        "storage",
      ),
    ).toBe(" · Source endpoint was stored empty. → storage");

    expect(
      formatSecurityEvidencePathCutEndpointSuffix("vm-a", "Hop destination was stored empty"),
    ).toBe(" · vm-a → Destination endpoint was stored empty.");
  });


  it("normalizes stored-empty honesty on cut endpoint headlines", () => {
    const cutPoint: SecurityEvidencePathCutPoint = {
      cutPointId: "cp-1",
      cutKind: "Node",
      fromNodeLabel: "storage",
      toNodeLabel: "Destination endpoint was stored empty",
      collapsedPathIds: [],
    };

    expect(formatCutPointHeadline(cutPoint)).toBe(
      "Resource cut · storage → Destination endpoint was stored empty.",
    );
  });

  it("normalizes generic endpoint omission copy on the source cut label", () => {
    expect(formatSecurityEvidencePathCutEndpointSuffix("Endpoint was not stored", "storage")).toBe(
      ` · ${SECURITY_EVIDENCE_PATH_CUT_SOURCE_ENDPOINT_NOT_STORED} → storage`,
    );
  });

  it("normalizes generic endpoint stored-empty copy on the destination cut label", () => {
    expect(
      formatSecurityEvidencePathCutEndpointSuffix("storage", "Endpoint was stored empty"),
    ).toBe(" · storage → Destination endpoint was stored empty.");
  });


  it("normalizes hop omission copy on cut endpoint labels", () => {
    expect(
      formatSecurityEvidencePathCutEndpointSuffix("Hop source was not stored", "storage-account"),
    ).toBe(` · ${SECURITY_EVIDENCE_PATH_CUT_SOURCE_ENDPOINT_NOT_STORED} → storage-account`);

    expect(
      formatSecurityEvidencePathCutEndpointSuffix("vm-a", "Hop destination was not stored."),
    ).toBe(` · vm-a → Destination endpoint was not stored.`);
  });
  it("normalizes mis-filed hop destination omission copy on the source cut label", () => {
    expect(
      formatSecurityEvidencePathCutEndpointSuffix("Hop destination was not stored.", "vm-a"),
    ).toBe(" · Destination endpoint was not stored. → vm-a");
  });

  it("normalizes mis-filed hop source omission copy on the destination cut label", () => {
    expect(
      formatSecurityEvidencePathCutEndpointSuffix("vm-a", "Hop source was not stored"),
    ).toBe(" · vm-a → Source endpoint was not stored.");
  });

  it("normalizes hop stored-empty copy on cut endpoint labels", () => {
    expect(
      formatSecurityEvidencePathCutEndpointSuffix("Hop source was stored empty", "storage"),
    ).toBe(" · Source endpoint was stored empty. → storage");
  });
  it("degrades missing endpoints", () => {
    expect(formatSecurityEvidencePathCutEndpointSuffix(" ", " ")).toBe(
      ` · ${SECURITY_EVIDENCE_PATH_CUT_ENDPOINT_PAIR_NOT_STORED}`,
    );
  });
});

describe("formatCutPointHeadline", () => {

  it("normalizes generic endpoint omission on cut headlines", () => {
    const cutPoint: SecurityEvidencePathCutPoint = {
      cutPointId: "cp-1",
      cutKind: "Node",
      fromNodeLabel: "Endpoint was not stored",
      toNodeLabel: "storage",
      collapsedPathIds: [],
    };

    expect(formatCutPointHeadline(cutPoint)).toBe(
      "Resource cut · " + SECURITY_EVIDENCE_PATH_CUT_SOURCE_ENDPOINT_NOT_STORED + " → storage",
    );
  });

  it("includes cut kind and endpoints", () => {
    const cutPoint: SecurityEvidencePathCutPoint = {
      cutPointId: "cp-1",
      cutKind: "  network boundary ",
      fromNodeLabel: "a",
      toNodeLabel: "b",
      collapsedPathIds: [],
    };

    expect(formatCutPointHeadline(cutPoint)).toBe("network boundary · a → b");
  });

  it("names the stored node and edge cut kinds", () => {
    const base: SecurityEvidencePathCutPoint = {
      cutPointId: "cp-1",
      cutKind: "Node",
      fromNodeLabel: "a",
      toNodeLabel: "b",
      collapsedPathIds: [],
    };

    expect(formatCutPointHeadline(base)).toBe("Resource cut · a → b");
    expect(formatCutPointHeadline({ ...base, cutKind: "Edge" })).toBe("Relationship cut · a → b");
  });

  it("normalizes hop node omission copy on ARM-qualified cut endpoint labels", () => {
    const cutPoint: SecurityEvidencePathCutPoint = {
      cutPointId: "cp-1",
      cutKind: "Node",
      fromNodeLabel:
        "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Compute/virtualMachines/Node name was not stored",
      toNodeLabel: "storage-account",
      collapsedPathIds: [],
    };

    expect(formatCutPointHeadline(cutPoint)).toBe(
      `Resource cut · ${SECURITY_EVIDENCE_PATH_NODE_NAME_NOT_STORED} → storage-account`,
    );
    expect(
      formatSecurityEvidencePathCutEndpointSuffix(cutPoint.fromNodeLabel, cutPoint.toNodeLabel),
    ).toBe(` · ${SECURITY_EVIDENCE_PATH_NODE_NAME_NOT_STORED} → storage-account`);
  });

  it("normalizes hop node omission copy on ARM-qualified cut endpoint labels", () => {
    const cutPoint: SecurityEvidencePathCutPoint = {
      cutPointId: "cp-1",
      cutKind: "Node",
      fromNodeLabel:
        "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Compute/virtualMachines/Node name was not stored",
      toNodeLabel: "storage-account",
      collapsedPathIds: [],
    };

    expect(formatCutPointHeadline(cutPoint)).toBe(
      `Resource cut · ${SECURITY_EVIDENCE_PATH_NODE_NAME_NOT_STORED} → storage-account`,
    );
    expect(
      formatSecurityEvidencePathCutEndpointSuffix(cutPoint.fromNodeLabel, cutPoint.toNodeLabel),
    ).toBe(` · ${SECURITY_EVIDENCE_PATH_NODE_NAME_NOT_STORED} → storage-account`);
  });

  it("normalizes persisted cut endpoint omission sentences on headlines", () => {
    const cutPoint: SecurityEvidencePathCutPoint = {
      cutPointId: "cp-1",
      cutKind: "Node",
      fromNodeLabel: "Source endpoint was not stored",
      toNodeLabel: "storage-account",
      collapsedPathIds: [],
    };

    expect(formatCutPointHeadline(cutPoint)).toBe(
      "Resource cut · Source endpoint was not stored. → storage-account",
    );
  });

  it("formats reader-facing cut kind labels stored as the cut kind field", () => {
    const base: SecurityEvidencePathCutPoint = {
      cutPointId: "cp-1",
      cutKind: "Resource cut",
      fromNodeLabel: "a",
      toNodeLabel: "b",
      collapsedPathIds: [],
    };

    expect(formatCutPointHeadline(base)).toBe("Resource cut · a → b");
    expect(formatCutPointHeadline({ ...base, cutKind: "relationship cut" })).toBe(
      "Relationship cut · a → b",
    );
  });


  it("formats enum cut kind labels with a cut suffix stored as the cut kind field", () => {
    const base: SecurityEvidencePathCutPoint = {
      cutPointId: "cp-1",
      cutKind: "Node cut",
      fromNodeLabel: "a",
      toNodeLabel: "b",
      collapsedPathIds: [],
    };

    expect(formatCutPointHeadline(base)).toBe("Resource cut · a → b");
    expect(formatCutPointHeadline({ ...base, cutKind: "Edge cut" })).toBe("Relationship cut · a → b");
  });

  it("formats partial cut kind display prefixes stored as the cut kind field", () => {
    const base: SecurityEvidencePathCutPoint = {
      cutPointId: "cp-1",
      cutKind: "Resource",
      fromNodeLabel: "a",
      toNodeLabel: "b",
      collapsedPathIds: [],
    };

    expect(formatCutPointHeadline(base)).toBe("Resource cut · a → b");
    expect(formatCutPointHeadline({ ...base, cutKind: "Relationship" })).toBe(
      "Relationship cut · a → b",
    );
  });

  it("names stored cut kinds regardless of casing", () => {
    const base: SecurityEvidencePathCutPoint = {
      cutPointId: "cp-1",
      cutKind: "node",
      fromNodeLabel: "a",
      toNodeLabel: "b",
      collapsedPathIds: [],
    };

    expect(formatCutPointHeadline(base)).toBe("Resource cut · a → b");
    expect(formatCutPointHeadline({ ...base, cutKind: "EDGE" })).toBe("Relationship cut · a → b");
  });
});

describe("formatSecurityEvidencePathCutPointExplanationSummaryDisplay", () => {
  it("withholds not-stored and stored-empty cut point summary honesty", () => {
    expect(
      formatSecurityEvidencePathCutPointExplanationSummaryDisplay({
        explanationSummary: "Cut point summary was not stored.",
        operationalCostClass: "RoleAssignment",
      }),
    ).toBeNull();
    expect(
      formatSecurityEvidencePathCutPointExplanationSummaryDisplay({
        explanationSummary: "Cut point summary was stored empty.",
        operationalCostClass: "RoleAssignment",
      }),
    ).toBeNull();
  });

  it("returns humanized summary copy when stored", () => {
    expect(
      formatSecurityEvidencePathCutPointExplanationSummaryDisplay({
        explanationSummary: "Lower operational cost RoleAssignment on this hop.",
        operationalCostClass: "RoleAssignment",
      }),
    ).toBe("Lower operational cost a role assignment on this hop.");
  });
});

describe("formatCutPointExplanationSummary", () => {
  it("humanizes operational cost class tokens case-insensitively", () => {
    const summary = formatCutPointExplanationSummary({
      explanationSummary: "Lower operational cost RoleAssignment on this hop.",
      operationalCostClass: "roleassignment",
    });

    expect(summary).toBe("Lower operational cost a role assignment on this hop.");
    expect(summary).not.toMatch(/RoleAssignment/);
  });


  it("humanizes embedded cost enums when the cost class field is blank", () => {
    expect(
      formatCutPointExplanationSummary({
        explanationSummary:
          "SA10-cut-v1: collapses ranked path(s) with operational cost NetworkNsG (leverage 1.2).",
        operationalCostClass: "",
      }),
    ).toBe(
      "SA10-cut-v1: collapses ranked path(s) with operational cost a network security group (leverage 1.2).",
    );
  });  it("humanizes reader-facing operational cost phrases stored in the summary", () => {
    expect(
      formatCutPointExplanationSummary({
        explanationSummary: "Lower operational cost network security group on this hop.",
        operationalCostClass: "NetworkNsG",
      }),
    ).toBe("Lower operational cost a network security group on this hop.");

    expect(
      formatCutPointExplanationSummary({
        explanationSummary: "Lower operational cost a role assignment on this hop.",
        operationalCostClass: "RoleAssignment",
      }),
    ).toBe("Lower operational cost a role assignment on this hop.");
  });


  it("humanizes Private Endpoint DNS operational cost tokens stored in the summary", () => {
    expect(
      formatCutPointExplanationSummary({
        explanationSummary:
          "collapses ranked path(s) with operational cost Private Endpoint DNS (leverage 1.0).",
        operationalCostClass: "PrivateEndpointDns",
      }),
    ).toBe("collapses ranked path(s) with operational cost private endpoint DNS (leverage 1.0).");
  });  it("humanizes spaced Network NsG operational cost tokens stored in the summary", () => {
    expect(
      formatCutPointExplanationSummary({
        explanationSummary:
          "collapses ranked path(s) with operational cost Network NsG (leverage 1.0).",
        operationalCostClass: "NetworkNsG",
      }),
    ).toBe("collapses ranked path(s) with operational cost a network security group (leverage 1.0).");
  });


  it("humanizes Identity Federation operational cost tokens stored in the summary", () => {
    expect(
      formatCutPointExplanationSummary({
        explanationSummary:
          "SA10-cut-v1: collapses 1 ranked path(s) with operational cost Identity Federation (leverage 1.1).",
        operationalCostClass: "IdentityFederation",
      }),
    ).toBe(
      "SA10-cut-v1: collapses 1 ranked path(s) with operational cost identity federation (leverage 1.1).",
    );
  });
  it("humanizes Unknown operational cost tokens stored in the summary", () => {
    expect(
      formatCutPointExplanationSummary({
        explanationSummary:
          "SA10-cut-v1: collapses 2 ranked path(s) with operational cost Unknown (leverage 0.5).",
        operationalCostClass: "Unknown",
      }),
    ).toBe(
      "SA10-cut-v1: collapses 2 ranked path(s) with operational cost not classified (leverage 0.5).",
    );
  });
  it("humanizes spaced PascalCase operational cost tokens stored in the summary", () => {
    expect(
      formatCutPointExplanationSummary({
        explanationSummary:
          "SA10-cut-v1: collapses 2 ranked path(s) with operational cost Public Access Property (leverage 1.2).",
        operationalCostClass: "PublicAccessProperty",
      }),
    ).toBe(
      "SA10-cut-v1: collapses 2 ranked path(s) with operational cost a public access setting (leverage 1.2).",
    );
  });
  it("humanizes generic endpoint honesty embedded in node-cut explanation summaries", () => {
    expect(
      formatCutPointExplanationSummary({
        explanationSummary:
          "SA10-cut-v1: removing node Endpoint was not stored. collapses 2 ranked path(s) with operational cost NetworkNsG (leverage 1.2).",
        operationalCostClass: "NetworkNsG",
      }),
    ).toBe(
      "SA10-cut-v1: removing node Source endpoint was not stored. collapses 2 ranked path(s) with operational cost a network security group (leverage 1.2).",
    );
  });


  it("humanizes hop omission copy embedded in edge-cut explanation summaries", () => {
    expect(
      formatCutPointExplanationSummary({
        explanationSummary:
          "SA10-cut-v1: removing edge RoleAssignment from Hop source was not stored to storage-account collapses 1 ranked path(s) with operational cost RoleAssignment (leverage 0.9).",
        operationalCostClass: "RoleAssignment",
      }),
    ).toBe(
      "SA10-cut-v1: removing edge RoleAssignment from Source endpoint was not stored. to storage-account collapses 1 ranked path(s) with operational cost a role assignment (leverage 0.9).",
    );
  });
  it("humanizes hop destination omission copy embedded in edge-cut explanation summaries", () => {
    expect(
      formatCutPointExplanationSummary({
        explanationSummary:
          "SA10-cut-v1: removing edge RoleAssignment from vm-a to Hop destination was not stored collapses 1 ranked path(s) with operational cost NetworkNsG (leverage 0.9).",
        operationalCostClass: "NetworkNsG",
      }),
    ).toBe(
      "SA10-cut-v1: removing edge RoleAssignment from vm-a to Destination endpoint was not stored. collapses 1 ranked path(s) with operational cost a network security group (leverage 0.9).",
    );
  });


  it("humanizes hop destination omission copy embedded in node-cut explanation summaries", () => {
    expect(
      formatCutPointExplanationSummary({
        explanationSummary:
          "SA10-cut-v1: removing node Hop destination was not stored. collapses 1 ranked path(s) with operational cost RoleAssignment (leverage 0.8).",
        operationalCostClass: "RoleAssignment",
      }),
    ).toBe(
      "SA10-cut-v1: removing node Destination endpoint was not stored. collapses 1 ranked path(s) with operational cost a role assignment (leverage 0.8).",
    );
  });
  it("humanizes hop source omission copy embedded in node-cut explanation summaries", () => {
    expect(
      formatCutPointExplanationSummary({
        explanationSummary:
          "SA10-cut-v1: removing node Hop source was not stored. collapses 2 ranked path(s) with operational cost PublicAccessProperty (leverage 1.0).",
        operationalCostClass: "PublicAccessProperty",
      }),
    ).toBe(
      "SA10-cut-v1: removing node Source endpoint was not stored. collapses 2 ranked path(s) with operational cost a public access setting (leverage 1.0).",
    );
  });


  it("humanizes hop destination stored-empty copy embedded in edge-cut explanation summaries", () => {
    expect(
      formatCutPointExplanationSummary({
        explanationSummary:
          "SA10-cut-v1: removing edge RoleAssignment from vm-a to Hop destination was stored empty collapses 1 ranked path(s) with operational cost NetworkNsG (leverage 0.9).",
        operationalCostClass: "NetworkNsG",
      }),
    ).toBe(
      "SA10-cut-v1: removing edge RoleAssignment from vm-a to Destination endpoint was stored empty. collapses 1 ranked path(s) with operational cost a network security group (leverage 0.9).",
    );
  });

  it("humanizes hop source stored-empty copy embedded in node-cut explanation summaries", () => {
    expect(
      formatCutPointExplanationSummary({
        explanationSummary:
          "SA10-cut-v1: removing node Hop source was stored empty. collapses 1 ranked path(s) with operational cost RoleAssignment (leverage 0.8).",
        operationalCostClass: "RoleAssignment",
      }),
    ).toBe(
      "SA10-cut-v1: removing node Source endpoint was stored empty. collapses 1 ranked path(s) with operational cost a role assignment (leverage 0.8).",
    );
  });
  it("humanizes hop source stored-empty copy embedded in edge-cut explanation summaries", () => {
    expect(
      formatCutPointExplanationSummary({
        explanationSummary:
          "SA10-cut-v1: removing edge RoleAssignment from Hop source was stored empty to storage-account collapses 1 ranked path(s) with operational cost RoleAssignment (leverage 0.9).",
        operationalCostClass: "RoleAssignment",
      }),
    ).toBe(
      "SA10-cut-v1: removing edge RoleAssignment from Source endpoint was stored empty. to storage-account collapses 1 ranked path(s) with operational cost a role assignment (leverage 0.9).",
    );
  });


  it("humanizes mis-filed hop destination omission copy in edge-cut explanation summaries", () => {
    expect(
      formatCutPointExplanationSummary({
        explanationSummary:
          "SA10-cut-v1: removing edge RoleAssignment from Hop destination was not stored to storage-account collapses 1 ranked path(s) with operational cost RoleAssignment (leverage 0.9).",
        operationalCostClass: "RoleAssignment",
      }),
    ).toBe(
      "SA10-cut-v1: removing edge RoleAssignment from Destination endpoint was not stored. to storage-account collapses 1 ranked path(s) with operational cost a role assignment (leverage 0.9).",
    );
  });

  it("humanizes mis-filed hop source omission copy in edge-cut explanation summaries", () => {
    expect(
      formatCutPointExplanationSummary({
        explanationSummary:
          "SA10-cut-v1: removing edge RoleAssignment from vm-a to Hop source was not stored collapses 1 ranked path(s) with operational cost NetworkNsG (leverage 0.9).",
        operationalCostClass: "NetworkNsG",
      }),
    ).toBe(
      "SA10-cut-v1: removing edge RoleAssignment from vm-a to Source endpoint was not stored. collapses 1 ranked path(s) with operational cost a network security group (leverage 0.9).",
    );
  });
  it("humanizes generic endpoint honesty embedded in edge-cut explanation summaries", () => {
    expect(
      formatCutPointExplanationSummary({
        explanationSummary:
          "SA10-cut-v1: removing edge RoleAssignment from Endpoint was not stored. to storage-account collapses 1 ranked path(s) with operational cost RoleAssignment (leverage 0.9).",
        operationalCostClass: "RoleAssignment",
      }),
    ).toBe(
      "SA10-cut-v1: removing edge RoleAssignment from Source endpoint was not stored. to storage-account collapses 1 ranked path(s) with operational cost a role assignment (leverage 0.9).",
    );
  });
});
