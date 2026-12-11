import { describe, expect, it } from "vitest";

import type { PublicIpAssessmentItem } from "./public-ip-assessment-api";
import { buildPublicIpAssessmentSummaryLead } from "./public-ip-assessment-summary-lead";

const BASE: PublicIpAssessmentItem = {
  publicIpResourceId: "/subscriptions/x/providers/Microsoft.Network/publicIPAddresses/a",
  ipAddress: "192.0.2.1",
  attachmentStatus: "attached",
  attachedResourceId: "/subscriptions/x/providers/Microsoft.Network/networkInterfaces/n",
  intendedReachability: "restrictiveControlPresent",
  evidence: [{ resourceRowId: "row", kind: "inboundDenyRulePresent", provenance: "ObservedFact" }],
};

describe("buildPublicIpAssessmentSummaryLead", () => {
  it("names the address and deny-rule limit when observed", () => {
    expect(buildPublicIpAssessmentSummaryLead(BASE)).toBe(
      "Address 192.0.2.1 has a recorded inbound deny rule in inventory; live reachability was not tested.",
    );
  });

  it("returns null when the row has no address", () => {
    expect(buildPublicIpAssessmentSummaryLead({ ...BASE, ipAddress: null })).toBeNull();
  });
});