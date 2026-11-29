import assert from "node:assert/strict";
import { it } from "vitest";

import type { PublicIpAssessmentItem } from "./public-ip-assessment-api";
import { publicIpAssessmentJustification } from "./public-ip-assessment-justification";

const item: PublicIpAssessmentItem = {
  publicIpResourceId: "/subscriptions/s/providers/Microsoft.Network/publicIPAddresses/pip",
  ipAddress: "192.0.2.1",
  attachmentStatus: "attached",
  attachedResourceId: "/subscriptions/s/providers/Microsoft.Network/networkInterfaces/nic",
  intendedReachability: "restrictiveControlPresent",
  evidence: [
    { resourceRowId: "0ac0aa42-69dc-4d01-851d-7f26b1eac7f2", kind: "publicNetworkAccessDisabled", provenance: "ObservedFact" },
    { resourceRowId: "bce746ab-8293-49ce-9a86-2d97e8b85969", kind: "inboundDenyRulePresent", provenance: "ObservedFact" },
  ],
};

function explanation(overrides: Partial<PublicIpAssessmentItem> = {}, gaps = false) {
  return publicIpAssessmentJustification({ ...item, ...overrides }, gaps).join(" ");
}

it("explains observed restrictions without treating a recorded deny as effective denial", () => {
  const text = explanation();
  assert.match(text, /direct attachment/);
  assert.match(text, /Public network access is recorded as disabled/);
  assert.match(text, /whether that rule matches this IP's traffic or takes precedence/);
  assert.match(text, /Observed reachability remains not assessed/);
  assert.doesNotMatch(text, /is safe|is blocked|is unreachable/i);
});

it("does not use inferred restrictions as observed facts", () => {
  const text = explanation({ evidence: item.evidence.map((entry) => ({ ...entry, provenance: "Inferred" })) });
  assert.match(text, /insufficient to describe a restrictive control/);
  assert.doesNotMatch(text, /is recorded as disabled|records an inbound deny rule/);
});

it("keeps a restriction marker without supporting evidence inconclusive", () => {
  assert.match(explanation({ evidence: [] }), /Missing control evidence does not establish that inbound access is permitted/);
});

it("does not contradict an inconclusive API assessment using a stray control citation", () => {
  const text = explanation({ intendedReachability: "insufficientEvidence" });
  assert.match(text, /insufficient to describe a restrictive control/);
  assert.doesNotMatch(text, /is recorded as disabled|records an inbound deny rule/);
});

it("explains the absence of a captured attachment without claiming current detachment", () => {
  const text = explanation({
    attachmentStatus: "noAttachmentObserved",
    attachedResourceId: null,
    intendedReachability: "noAttachmentInEvidence",
  });
  assert.match(text, /This capture records no direct attachment/);
  assert.match(text, /current attachment and exposure require further evidence/);
  assert.doesNotMatch(text, /is detached|is unreachable|is safe|records an inbound deny rule/);
});

it("keeps missing and unrecognized attachment states inconclusive", () => {
  for (const overrides of [
    { attachedResourceId: null },
    { attachmentStatus: "unknown" },
    { attachmentStatus: "futureStatus" },
  ]) {
    const text = explanation(overrides);
    assert.match(text, /does not resolve a single attachment/);
    assert.doesNotMatch(text, /is recorded as disabled|records an inbound deny rule/);
  }
});

it("explains unavailable addresses and incomplete snapshots", () => {
  const text = explanation({ ipAddress: null }, true);
  assert.match(text, /address and address family remain unknown/);
  assert.match(text, /snapshot has capture gaps/);
  assert.match(text, /Additional public IPs, attachments, or controls may be absent/);
});

it("supports IPv6 without adding capture gaps to a complete snapshot", () => {
  const text = explanation({ ipAddress: "2001:db8::1" });
  assert.doesNotMatch(text, /no usable IP address|snapshot has capture gaps/);
  assert.match(text, /Observed reachability remains not assessed/);
});

it("does not expose identifiers or arbitrary evidence text through the explanation", () => {
  const text = explanation({
    evidence: [{ resourceRowId: "secret-row", kind: "<script>unsafe</script>", provenance: "ObservedFact" }],
  });
  assert.doesNotMatch(text, /secret-row|<script>|subscriptions/);
  assert.match(text, /insufficient to describe a restrictive control/);
});
