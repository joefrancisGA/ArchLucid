import { describe, expect, it } from "vitest";

import { resolveInfraEvidenceOutlineNodeProvenanceClass } from "@/lib/infra-evidence/resolve-infra-evidence-outline-node-provenance-class";

describe("resolveInfraEvidenceOutlineNodeProvenanceClass", () => {
  it("marks unknown inventory rows as not verifiable", () => {
    expect(
      resolveInfraEvidenceOutlineNodeProvenanceClass({
        id: "n1",
        label: "—",
        resourceType: null,
        resourceGroup: null,
        connectionState: "Unknown",
      }),
    ).toBe("not-verifiable");
  });

  it("marks connected resources as evidence-backed", () => {
    expect(
      resolveInfraEvidenceOutlineNodeProvenanceClass({
        id: "n1",
        label: "core-vnet",
        resourceType: "Microsoft.Network/virtualNetworks",
        resourceGroup: "rg-network",
        connectionState: "Connected",
        seedNodeId: "seed-1",
      }),
    ).toBe("evidence-backed");
  });
});