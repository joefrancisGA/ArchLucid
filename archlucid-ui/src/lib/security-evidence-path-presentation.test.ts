import { describe, expect, it } from "vitest";

import {
  explainSecurityEvidenceProvenanceKind,
  formatSecurityEvidencePathConfidenceBandLabel,
  formatSecurityEvidencePathConfidenceWhyMessage,
  formatSecurityEvidencePathHopBandMeaning,
  formatSecurityEvidencePathWeakestHopCapLine,
  formatSecurityEvidencePathHopCalloutPrefix,
  formatSecurityEvidencePathDimensionLine,
  formatSecurityEvidencePathRoutingRoleLabel,
  formatSecurityEvidencePathRoutingProvenanceKindLabel,
  formatSecurityEvidencePathHopNarrative,
  formatSecurityEvidencePathOmissionSummary,
  formatSecurityEvidencePathHopOrdinalDisplay,
  formatSecurityEvidencePathRankLead,
  formatSecurityEvidencePathRankTagLabel,
  formatSecurityEvidencePathKindLabel,
  formatSecurityEvidencePathRelationshipLabel,
  formatSecurityEvidenceProvenanceKindLabel,
  isInsufficientEvidencePathConfidenceBand,
  securityEvidencePathKindCode,
  securityEvidencePathConfidenceBandCode,
  securityEvidencePathConfidenceBandStatusKind,
  isSecurityEvidenceStoredFieldOmission,
  normalizeSecurityEvidenceStoredHonestyCopy,
  securityEvidencePathStoredText,
} from "@/lib/security-evidence-path-presentation";
import {
  SECURITY_EVIDENCE_PATH_HOP_ORDER_NOT_STORED,
  SECURITY_EVIDENCE_PATH_NODE_NAME_NOT_STORED,
  SECURITY_EVIDENCE_PATH_NODE_NAME_STORED_EMPTY,
  SECURITY_EVIDENCE_PATH_RELATIONSHIP_TYPE_NOT_STORED,
  securityEvidencePathHopNodeIsInternetBoundary,
  securityEvidencePathHopNodeName,
} from "@/lib/security-evidence-path-types";

describe("security-evidence-path-presentation", () => {
  it("treats stored-empty honesty copy as a stored-field omission", () => {
    expect(isSecurityEvidenceStoredFieldOmission("Proposed change was stored empty.")).toBe(true);
    expect(isSecurityEvidenceStoredFieldOmission("Proposed change was stored empty")).toBe(true);
    expect(normalizeSecurityEvidenceStoredHonestyCopy("Proposed change was stored empty")).toBe(
      "Proposed change was stored empty.",
    );
  });

  it("formats hop ordinals and trims stored omission text", () => {
    expect(formatSecurityEvidencePathHopOrdinalDisplay(2)).toBe("2");
    expect(formatSecurityEvidencePathHopOrdinalDisplay(null)).toBe(SECURITY_EVIDENCE_PATH_HOP_ORDER_NOT_STORED);
    expect(securityEvidencePathStoredText("  proposed  ", "Proposed change was not stored.")).toBe("proposed");
    expect(securityEvidencePathStoredText("   ", "Blast radius was not stored.")).toBe(
      "Blast radius was not stored.",
    );
  });

  it("normalizes echoed omission sentences for stored text fields", () => {
    expect(securityEvidencePathStoredText(
      "Inference source was not stored",
      "Inference source was not stored.",
    )).toBe("Inference source was not stored.");
    expect(securityEvidencePathStoredText(
      "Routing display name was not stored",
      "Routing display name was not stored.",
    )).toBe("Routing display name was not stored.");
  });

  it("formats provenance and confidence band labels in sentence case", () => {
    expect(formatSecurityEvidenceProvenanceKindLabel("ObservedFact")).toBe(
      "Read from collected evidence. Not observed traffic by itself.",
    );
    expect(formatSecurityEvidenceProvenanceKindLabel("AiInference")).toBe("AI inference");
    expect(formatSecurityEvidencePathConfidenceBandLabel("HighlyLikely")).toBe(
      "Stored band: Highly likely. Not a probability and not observed traffic.",
    );
    expect(formatSecurityEvidencePathConfidenceBandLabel("Confirmed")).toBe(
      "Stored band: Confirmed. Not observed traffic.",
    );
    expect(formatSecurityEvidencePathConfidenceBandLabel("InsufficientEvidence")).toBe("Insufficient evidence");
    expect(formatSecurityEvidenceProvenanceKindLabel("")).toBe("Provenance kind was stored empty.");
    expect(formatSecurityEvidencePathConfidenceBandLabel("")).toBe("Confidence band was stored empty.");
    expect(formatSecurityEvidencePathConfidenceBandLabel("UnknownBand")).toBe(
      "Confidence band was not recognized.",
    );
    expect(formatSecurityEvidenceProvenanceKindLabel("UnknownKind")).toBe(
      "Provenance kind was not recognized.",
    );
  });

  it("labels missing band and provenance honestly (P-13, P-14)", () => {
    expect(formatSecurityEvidencePathConfidenceBandLabel(null)).toBe("Confidence band was not stored.");
    expect(formatSecurityEvidenceProvenanceKindLabel(null)).toBe("Provenance kind was not stored.");
    expect(formatSecurityEvidencePathConfidenceBandLabel("")).toBe("Confidence band was stored empty.");
    expect(formatSecurityEvidenceProvenanceKindLabel("")).toBe("Provenance kind was stored empty.");
  });


  it("names path kind, provenance, and confidence enums regardless of stored casing", () => {
    expect(formatSecurityEvidencePathKindLabel("privilege")).toBe("Privilege");
    expect(formatSecurityEvidenceProvenanceKindLabel("derivedfact")).toBe("Derived fact");
    expect(formatSecurityEvidencePathConfidenceBandLabel("highlylikely")).toBe(
      "Stored band: Highly likely. Not a probability and not observed traffic.",
    );
    expect(explainSecurityEvidenceProvenanceKind("derivedfact")).toBe(
      "This hop was calculated from collected evidence. It is not a separately observed hop.",
    );
    expect(formatSecurityEvidencePathKindLabel("privilege")).not.toMatch(/not recognized/i);
  });

  it("maps path kinds to reader-facing labels and preserves unknown values", () => {
    expect(formatSecurityEvidencePathKindLabel("IntendedReachability")).toBe(
      "Intended reachability. Observed reachability was not stored.",
    );
    expect(formatSecurityEvidencePathKindLabel("Privilege")).toBe("Privilege");
    expect(formatSecurityEvidencePathKindLabel("CapabilityToFlow")).toBe(
      "May access. Observed use was not stored.",
    );
    expect(formatSecurityEvidencePathKindLabel("FutureKind")).toBe("Path kind was not recognized.");
    expect(formatSecurityEvidencePathKindLabel(null)).toBe("Path kind was not stored.");
    expect(formatSecurityEvidencePathKindLabel("")).toBe("Path kind was stored empty.");
  });
  it("formats partial reader-facing path kind labels stored as the path kind field", () => {
    expect(formatSecurityEvidencePathKindLabel("Intended reachability")).toBe(
      "Intended reachability. Observed reachability was not stored.",
    );
    expect(formatSecurityEvidencePathKindLabel("May access")).toBe(
      "May access. Observed use was not stored.",
    );
    expect(securityEvidencePathKindCode("Intended reachability")).toBe("IntendedReachability");
    expect(securityEvidencePathKindCode("May access")).toBe("CapabilityToFlow");
  });

  it("formats reader-facing path kind labels stored as the path kind field", () => {
    expect(formatSecurityEvidencePathKindLabel(
      "Intended reachability. Observed reachability was not stored.",
    )).toBe("Intended reachability. Observed reachability was not stored.");
    expect(formatSecurityEvidencePathKindLabel(
      "May access. Observed use was not stored.",
    )).toBe("May access. Observed use was not stored.");
  });

  it("formats partial reader-facing provenance labels stored as the hop provenance field", () => {
    expect(formatSecurityEvidenceProvenanceKindLabel("Read from collected evidence")).toBe(
      "Read from collected evidence. Not observed traffic by itself.",
    );
    expect(formatSecurityEvidenceProvenanceKindLabel("Read from collected evidence")).not.toMatch(/not recognized/i);
    expect(explainSecurityEvidenceProvenanceKind("Read from collected evidence")).toBe(
      "This hop was read from collected evidence.",
    );
  });

  it("names the stored blast-radius, toxic-combination, and four-reality path kinds", () => {
    expect(formatSecurityEvidencePathKindLabel("SharedControlBlastRadius")).toBe("Shared control blast radius");
    expect(formatSecurityEvidencePathKindLabel("ToxicCombination")).toBe("Toxic combination");
    expect(formatSecurityEvidencePathKindLabel("FourRealityDrift")).toBe("Four-reality drift");
    expect(formatSecurityEvidencePathKindLabel("SharedControlBlastRadius")).not.toBe("Path kind was not recognized.");
    expect(formatSecurityEvidencePathKindLabel("FutureKind")).toBe("Path kind was not recognized.");
  });



  it("maps confidence band codes when the API stored reader-facing band labels", () => {
    expect(securityEvidencePathConfidenceBandCode("Highly likely")).toBe("HighlyLikely");
    expect(securityEvidencePathConfidenceBandCode("Possible")).toBe("Possible");
    expect(securityEvidencePathConfidenceBandCode("Insufficient evidence")).toBe("InsufficientEvidence");
    expect(securityEvidencePathConfidenceBandCode("High")).toBe("");
    expect(securityEvidencePathConfidenceBandCode("Confidence band was not recognized.")).toBe("");
  });

  it("maps confidence bands to enterprise status kinds regardless of casing", () => {
    expect(securityEvidencePathConfidenceBandStatusKind("highlylikely")).toBe("ready");
    expect(securityEvidencePathConfidenceBandStatusKind("confirmed")).toBe("ready");
    expect(securityEvidencePathConfidenceBandStatusKind("insufficientevidence")).toBe("needs-attention");
    expect(securityEvidencePathConfidenceBandStatusKind("highlylikely")).not.toBe("neutral");
  });

  it("classifies insufficient-evidence bands case-insensitively for remediation filters", () => {
    expect(isInsufficientEvidencePathConfidenceBand("InsufficientEvidence")).toBe(true);
    expect(isInsufficientEvidencePathConfidenceBand("insufficientevidence")).toBe(true);
    expect(isInsufficientEvidencePathConfidenceBand("HighlyLikely")).toBe(false);
    expect(isInsufficientEvidencePathConfidenceBand("")).toBe(false);
  });

  it("maps confidence bands to enterprise status kinds without percentages", () => {
    expect(securityEvidencePathConfidenceBandStatusKind("Confirmed")).toBe("ready");
    expect(securityEvidencePathConfidenceBandStatusKind("Possible")).toBe("needs-attention");
  });

  it("maps hop relationship labels with configured-not-observed honesty", () => {
    expect(formatSecurityEvidencePathRelationshipLabel("USES_IDENTITY")).toBe(
      "Identity is assigned. Use of that identity was not stored.",
    );
    expect(formatSecurityEvidencePathRelationshipLabel("MEMBER_OF")).toBe(
      "Group membership was stored. Observed use of that membership was not stored.",
    );
    expect(formatSecurityEvidencePathRelationshipLabel("PossibleMovement")).toBe(
      "Possible movement. An observed move was not stored.",
    );
    expect(formatSecurityEvidencePathRelationshipLabel("UnrestrictedEgress")).toBe(
      "Declared NSG allow. Observed egress was not stored.",
    );
    expect(formatSecurityEvidencePathRelationshipLabel("InsufficientEvidenceEgress")).toBe(
      "Egress was not stored as verified. This is not a partial pass.",
    );
    expect(formatSecurityEvidencePathRelationshipLabel("SharedControlFanOut")).toBe(
      "Shared control fan-out. This line is not one observed path.",
    );
  });
  it("names stored hop edge types instead of calling them unrecognized", () => {
    expect(formatSecurityEvidencePathRelationshipLabel("public-network-access")).toBe(
      "Public network hop. Observed traffic was not stored.",
    );
    expect(formatSecurityEvidencePathRelationshipLabel("possible-movement")).toBe(
      "Possible movement. An observed move was not stored.",
    );
    expect(formatSecurityEvidencePathRelationshipLabel("unrestricted-egress")).toBe(
      "Declared NSG allow. Observed egress was not stored.",
    );
    expect(formatSecurityEvidencePathRelationshipLabel("shared-control-fan-out")).toBe(
      "Shared control fan-out. This line is not one observed path.",
    );
    expect(formatSecurityEvidencePathRelationshipLabel("egress-not-collected-or-unverified")).toBe(
      "Egress was not stored as verified. This is not a partial pass.",
    );
    expect(formatSecurityEvidencePathRelationshipLabel("public-network-access")).not.toMatch(/not recognized/i);
  });

  it("names a stored four-reality drift hop", () => {
    expect(formatSecurityEvidencePathRelationshipLabel("four-reality-drift")).toBe(
      "Four-reality drift. This hop is the stored widening of public access.",
    );
    expect(formatSecurityEvidencePathRelationshipLabel("four-reality-drift")).not.toMatch(/not recognized/i);
  });


  it("explains derived and observed provenance without overstating observation", () => {
    expect(explainSecurityEvidenceProvenanceKind("DerivedFact")).toBe(
      "This hop was calculated from collected evidence. It is not a separately observed hop.",
    );
  });



  it("names PascalCase and kebab SecureNow hop tokens regardless of stored casing", () => {
    expect(formatSecurityEvidencePathRelationshipLabel("possibleMovement")).toBe(
      "Possible movement. An observed move was not stored.",
    );
    expect(formatSecurityEvidencePathRelationshipLabel("PUBLIC-NETWORK-ACCESS")).toBe(
      "Public network hop. Observed traffic was not stored.",
    );
    expect(formatSecurityEvidencePathRelationshipLabel("roleassignment")).toBe(
      "Role is assigned. Observed use was not stored.",
    );
    expect(formatSecurityEvidencePathRelationshipLabel("possibleMovement")).not.toMatch(/not recognized/i);
  });

  it("names data-plane read and write hops with configured-not-observed honesty", () => {
    expect(formatSecurityEvidencePathRelationshipLabel("CAN_WRITE")).toBe(
      "Role allows write. This is not observed use.",
    );
    expect(formatSecurityEvidencePathRelationshipLabel("can_write")).toBe(
      "Role allows write. This is not observed use.",
    );
    expect(formatSecurityEvidencePathRelationshipLabel("CAN_WRITE")).not.toMatch(/not recognized/i);
    expect(formatSecurityEvidencePathRelationshipLabel("can_write")).not.toMatch(/not recognized/i);
  });

  it("names privilege-path RBAC hop edge types with configured-not-observed honesty", () => {
    expect(formatSecurityEvidencePathRelationshipLabel("HAS_ROLE")).toBe(
      "Role is assigned. Observed use was not stored.",
    );
    expect(formatSecurityEvidencePathRelationshipLabel("CAN_GRANT_ROLE")).toBe(
      "Role can grant role. This is not observed use.",
    );
    expect(formatSecurityEvidencePathRelationshipLabel("HAS_ROLE")).not.toMatch(/not recognized/i);
    expect(formatSecurityEvidencePathRelationshipLabel("CAN_GRANT_ROLE")).not.toMatch(/not recognized/i);
  });

  it("names identity assume and federate hop edge types with configured-not-observed honesty", () => {
    expect(formatSecurityEvidencePathRelationshipLabel("CAN_ASSUME")).toBe(
      "May assume this identity. An assumption was not observed.",
    );
    expect(formatSecurityEvidencePathRelationshipLabel("FEDERATES_AS")).toBe(
      "Federated credential is configured. This is not an observed sign-in.",
    );
    expect(formatSecurityEvidencePathRelationshipLabel("CAN_ASSUME")).not.toMatch(/not recognized/i);
    expect(formatSecurityEvidencePathRelationshipLabel("FEDERATES_AS")).not.toMatch(/not recognized/i);
  });

  it("names privilege escalation control hops with configured-not-observed honesty", () => {
    expect(formatSecurityEvidencePathRelationshipLabel("CAN_CONTROL_CODE")).toBe(
      "Role can control code. This is not an observed deployment.",
    );
    expect(formatSecurityEvidencePathRelationshipLabel("CAN_ADD_CREDENTIAL")).toBe(
      "Role can add credential. This is not observed use.",
    );
    expect(formatSecurityEvidencePathRelationshipLabel("CAN_CONTROL_CODE")).not.toMatch(/not recognized/i);
    expect(formatSecurityEvidencePathRelationshipLabel("CAN_ADD_CREDENTIAL")).not.toMatch(/not recognized/i);
  });

  it("names reach and may-access hop edge types with configured-not-observed honesty", () => {
    expect(formatSecurityEvidencePathRelationshipLabel("CAN_REACH")).toBe(
      "Reachable target was stored. Observed reachability was not stored.",
    );
    expect(formatSecurityEvidencePathRelationshipLabel("MAY_ACCESS")).toBe(
      "Authorization may allow access. Observed use was not stored.",
    );
    expect(formatSecurityEvidencePathRelationshipLabel("CAN_REACH")).not.toMatch(/not recognized/i);
    expect(formatSecurityEvidencePathRelationshipLabel("MAY_ACCESS")).not.toMatch(/not recognized/i);
  });

  it("names reachability inventory hop edge types with configured-not-observed honesty", () => {
    expect(formatSecurityEvidencePathRelationshipLabel("ROUTES_TO")).toBe(
      "Route was stored. Observed traffic was not stored.",
    );
    expect(formatSecurityEvidencePathRelationshipLabel("EXPOSES")).toBe(
      "Exposure target was stored. A public IP attachment was not stored.",
    );
    expect(formatSecurityEvidencePathRelationshipLabel("CONNECTS_TO")).toBe(
      "Connection was stored. Observed traffic was not stored.",
    );
    expect(formatSecurityEvidencePathRelationshipLabel("ROUTES_TO")).not.toMatch(/not recognized/i);
    expect(formatSecurityEvidencePathRelationshipLabel("EXPOSES")).not.toMatch(/not recognized/i);
    expect(formatSecurityEvidencePathRelationshipLabel("CONNECTS_TO")).not.toMatch(/not recognized/i);
  });

  it("names structural inventory hop edge types with configured-not-observed honesty", () => {
    expect(formatSecurityEvidencePathRelationshipLabel("DEPENDS_ON")).toBe(
      "Dependency was stored. Observed use was not stored.",
    );
    expect(formatSecurityEvidencePathRelationshipLabel("PROTECTS")).toBe(
      "Protection link was stored. Observed protection was not stored.",
    );
    expect(formatSecurityEvidencePathRelationshipLabel("APPLIES_TO")).toBe(
      "Applies-to link was stored. Enforcement was not observed.",
    );
    expect(formatSecurityEvidencePathRelationshipLabel("DEPENDS_ON")).not.toMatch(/not recognized/i);
    expect(formatSecurityEvidencePathRelationshipLabel("PROTECTS")).not.toMatch(/not recognized/i);
    expect(formatSecurityEvidencePathRelationshipLabel("APPLIES_TO")).not.toMatch(/not recognized/i);
  });

  it("names peering and containment hop edge types with configured-not-observed honesty", () => {
    expect(formatSecurityEvidencePathRelationshipLabel("PEERS_WITH")).toBe(
      "A remote network id was stored. Peering state was not stored.",
    );
    expect(formatSecurityEvidencePathRelationshipLabel("CONTAINS")).toBe(
      "Contained in the inventory layout. This is not an observed dependency.",
    );
    expect(formatSecurityEvidencePathRelationshipLabel("CONTAINS_RESOURCE")).toBe(
      "Contained in the inventory layout. This is not an observed dependency.",
    );
    expect(formatSecurityEvidencePathRelationshipLabel("PEERS_WITH")).not.toMatch(/not recognized/i);
    expect(formatSecurityEvidencePathRelationshipLabel("CONTAINS")).not.toMatch(/not recognized/i);
  });


  it("names a privilege hop when role actions are not on the data-plane map", () => {
    expect(formatSecurityEvidencePathRelationshipLabel("unknown-role-actions")).toBe(
      "Role actions were not on the data-plane map. Observed use was not stored.",
    );
    expect(formatSecurityEvidencePathRelationshipLabel("unknown-role-actions")).not.toMatch(/not recognized/i);
  });

  it("names a stored relates-to hop and legacy RoleAssignment alias", () => {
    expect(formatSecurityEvidencePathRelationshipLabel("RELATES_TO")).toBe(
      "A relates-to link was stored. A more specific relationship was not stored.",
    );
    expect(formatSecurityEvidencePathRelationshipLabel("RELATES_TO")).not.toMatch(/not recognized/i);
    expect(formatSecurityEvidencePathRelationshipLabel("RoleAssignment")).toBe(
      "Role is assigned. Observed use was not stored.",
    );
    expect(formatSecurityEvidencePathRelationshipLabel("RoleAssignment")).not.toMatch(/no reviewer label/i);
  });


  it("treats stored relationship-type omission sentences as missing edge values", () => {
    expect(formatSecurityEvidencePathRelationshipLabel("Relationship type was stored empty.")).toBe(
      "Relationship type was stored empty.",
    );
    expect(formatSecurityEvidencePathRelationshipLabel("Relationship type was stored empty.")).not.toMatch(
      /Relationship type Relationship type was stored empty/i,
    );
    expect(formatSecurityEvidencePathRelationshipLabel("Relationship type was not stored")).toBe(
      SECURITY_EVIDENCE_PATH_RELATIONSHIP_TYPE_NOT_STORED,
    );
  });

  it("uses an explicit absence label when a relationship is not stored", () => {
    expect(formatSecurityEvidencePathRelationshipLabel("CAN_READ")).toBe(
      "Role allows read. This is not observed use.",
    );
    expect(formatSecurityEvidencePathRelationshipLabel("FutureRelationship")).toBe(
      "Relationship type FutureRelationship was not recognized.",
    );
    expect(formatSecurityEvidencePathRelationshipLabel("")).toBe(SECURITY_EVIDENCE_PATH_RELATIONSHIP_TYPE_NOT_STORED);
    expect(formatSecurityEvidencePathRelationshipLabel(null)).toBe(
      SECURITY_EVIDENCE_PATH_RELATIONSHIP_TYPE_NOT_STORED,
    );
    expect(formatSecurityEvidencePathRelationshipLabel("Relationship type was not stored")).toBe(
      SECURITY_EVIDENCE_PATH_RELATIONSHIP_TYPE_NOT_STORED,
    );
    expect(formatSecurityEvidencePathRelationshipLabel("Relationship was not stored.")).toBe(
      SECURITY_EVIDENCE_PATH_RELATIONSHIP_TYPE_NOT_STORED,
    );
  });




  it("treats stored path-kind omission sentences as missing kind values", () => {
    expect(formatSecurityEvidencePathKindLabel("Path kind was not stored.")).toBe("Path kind was not stored.");
    expect(formatSecurityEvidencePathKindLabel("Path kind was stored empty.")).toBe("Path kind was stored empty.");
    expect(formatSecurityEvidencePathKindLabel("Path kind was not stored.")).not.toMatch(/not recognized/i);
  });

  it("treats stored provenance omission sentences on routing rows as missing kind values", () => {
    expect(formatSecurityEvidencePathRoutingProvenanceKindLabel("Provenance kind was not stored.")).toBe(
      "Provenance kind was not stored.",
    );
    expect(formatSecurityEvidencePathRoutingProvenanceKindLabel("Provenance kind was stored empty.")).toBe(
      "Provenance kind was stored empty.",
    );
    expect(formatSecurityEvidencePathRoutingProvenanceKindLabel("Provenance kind was not stored.")).not.toMatch(
      /not recognized/i,
    );
  });

  it("treats stored provenance-kind omission sentences as missing kind values", () => {
    expect(formatSecurityEvidenceProvenanceKindLabel("Provenance kind was not stored.")).toBe(
      "Provenance kind was not stored.",
    );
    expect(formatSecurityEvidenceProvenanceKindLabel("Provenance kind was stored empty.")).toBe(
      "Provenance kind was stored empty.",
    );
    expect(formatSecurityEvidenceProvenanceKindLabel("Provenance kind was not stored.")).not.toMatch(/not recognized/i);
    expect(explainSecurityEvidenceProvenanceKind("Provenance kind was not stored.")).toBeNull();
  });

  it("treats stored confidence-band omission sentences as missing band values", () => {
    expect(formatSecurityEvidencePathConfidenceBandLabel("Confidence band was not stored.")).toBe(
      "Confidence band was not stored.",
    );
    expect(formatSecurityEvidencePathConfidenceBandLabel("Confidence band was stored empty.")).toBe(
      "Confidence band was stored empty.",
    );
    expect(formatSecurityEvidencePathConfidenceBandLabel("Confidence band was not stored.")).not.toMatch(/not recognized/i);
    expect(securityEvidencePathConfidenceBandStatusKind("Confidence band was not stored.")).toBe("neutral");
  });

  it("detects Internet boundary node labels regardless of casing", () => {
    expect(securityEvidencePathHopNodeIsInternetBoundary("Internet")).toBe(true);
    expect(securityEvidencePathHopNodeIsInternetBoundary("internet")).toBe(true);
    expect(securityEvidencePathHopNodeIsInternetBoundary("INTERNET")).toBe(true);
    expect(securityEvidencePathHopNodeIsInternetBoundary("App gateway")).toBe(false);
  });


  it("treats stored hop node omission sentences as missing node labels", () => {
    expect(securityEvidencePathHopNodeName("Node name was not stored")).toBe(SECURITY_EVIDENCE_PATH_NODE_NAME_NOT_STORED);
    expect(securityEvidencePathHopNodeName("Node name was not stored.")).toBe(SECURITY_EVIDENCE_PATH_NODE_NAME_NOT_STORED);
    expect(securityEvidencePathHopNodeName("Node name was stored empty.")).toBe(SECURITY_EVIDENCE_PATH_NODE_NAME_STORED_EMPTY);
    expect(securityEvidencePathHopNodeIsInternetBoundary("Node name was not stored.")).toBe(false);
    expect(
      securityEvidencePathHopNodeName(
        "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Compute/virtualMachines/Node name was not stored",
      ),
    ).toBe(SECURITY_EVIDENCE_PATH_NODE_NAME_NOT_STORED);
  });

  it("leads hop labels with the trailing resource name", () => {
    expect(securityEvidencePathHopNodeName("/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/logs")).toBe(
      "logs",
    );
    expect(securityEvidencePathHopNodeName("Internet")).toBe("Internet");
    expect(securityEvidencePathHopNodeName("")).toBe("Node name was stored empty.");
  });

  it("builds confidence why copy for Possible and InsufficientEvidence regardless of casing", () => {
    expect(formatSecurityEvidencePathConfidenceWhyMessage("insufficientevidence")).toBe(
      "This result stays open because the cited evidence does not support a stronger band.",
    );
    expect(formatSecurityEvidencePathConfidenceWhyMessage("possible")).toContain("Possible");
    expect(formatSecurityEvidencePathConfidenceWhyMessage("Confirmed")).toBeNull();
    expect(formatSecurityEvidencePathConfidenceWhyMessage("highlylikely")).toBeNull();
  });

  it("builds confidence why copy when the API stored hop band meaning text", () => {
    expect(formatSecurityEvidencePathConfidenceWhyMessage("Possible. An observed flow was not stored.")).toContain(
      "Possible",
    );
    expect(formatSecurityEvidencePathConfidenceWhyMessage(
      "Insufficient evidence. An observed flow was not stored.",
    )).toContain("cited evidence");
    expect(formatSecurityEvidencePathConfidenceBandLabel("Possible. An observed flow was not stored.")).toBe("Possible");
    expect(securityEvidencePathConfidenceBandStatusKind("Possible. An observed flow was not stored.")).toBe(
      "needs-attention",
    );
  });

  it("does not append observed-flow copy when hop band was not recognized", () => {
    expect(formatSecurityEvidencePathHopBandMeaning("UnknownBand")).toBeNull();
    expect(formatSecurityEvidencePathHopBandMeaning("legacy-band")).toBeNull();
  });

  it("does not append observed-flow copy when hop band was stored empty", () => {
    expect(formatSecurityEvidencePathHopBandMeaning("")).toBeNull();
    expect(formatSecurityEvidencePathHopBandMeaning("   ")).toBeNull();
  });

  it("formats reader-facing confidence labels stored as the hop band field", () => {
    expect(formatSecurityEvidencePathConfidenceBandLabel("Highly likely")).toBe(
      "Stored band: Highly likely. Not a probability and not observed traffic.",
    );
    expect(formatSecurityEvidencePathHopBandMeaning("Highly likely")).toBe(
      "Stored band: Highly likely. Not a probability and not observed traffic. An observed flow was not stored.",
    );
    expect(formatSecurityEvidencePathConfidenceBandLabel("Probable")).toBe("Probable");
  });

  it("separates a short hop band from the observed-flow note", () => {
    expect(formatSecurityEvidencePathHopBandMeaning("Probable")).toBe(
      "Probable. An observed flow was not stored.",
    );
    expect(formatSecurityEvidencePathHopBandMeaning("Possible")).toBe(
      "Possible. An observed flow was not stored.",
    );
    expect(formatSecurityEvidencePathHopBandMeaning("InsufficientEvidence")).toBe(
      "Insufficient evidence. An observed flow was not stored.",
    );
    expect(formatSecurityEvidencePathHopBandMeaning("Confirmed")).toBe(
      "Stored band: Confirmed. Not observed traffic. An observed flow was not stored.",
    );
    expect(formatSecurityEvidencePathHopBandMeaning(null)).toBeNull();
  });

  it("names bands inside the weakest-hop cap line when bands are reader-facing labels", () => {
    expect(formatSecurityEvidencePathWeakestHopCapLine("Highly likely", 2, "Possible")).toBe(
      "Path band Highly likely is capped by weakest hop 2 (Possible). Stronger path bands are not claimed.",
    );
    expect(formatSecurityEvidencePathWeakestHopCapLine("Highly likely", 2, "Possible")).not.toContain(
      "not recognized",
    );
  });

  it("names a confirmed path band inside the weakest-hop cap line", () => {
    expect(formatSecurityEvidencePathWeakestHopCapLine("Confirmed", 2, "HighlyLikely")).toBe(
      "Path band Confirmed is capped by weakest hop 2 (Highly likely). Stronger path bands are not claimed.",
    );
    expect(formatSecurityEvidencePathWeakestHopCapLine("Confirmed", 2, "HighlyLikely")).not.toContain(
      "Stored band:",
    );
  });

  it("names bands inside the weakest-hop cap line when stored-band hop meaning was persisted", () => {
    const hopMeaning =
      "Stored band: Highly likely. Not a probability and not observed traffic. An observed flow was not stored.";
    expect(formatSecurityEvidencePathConfidenceBandLabel(hopMeaning)).toBe(
      "Stored band: Highly likely. Not a probability and not observed traffic.",
    );
    expect(formatSecurityEvidencePathWeakestHopCapLine("Confirmed", 1, hopMeaning)).toBe(
      "Path band Confirmed is capped by weakest hop 1 (Highly likely). Stronger path bands are not claimed.",
    );
    expect(formatSecurityEvidencePathWeakestHopCapLine("Confirmed", 1, hopMeaning)).not.toContain("not recognized");
  });

  it("does not repeat rank or hop when the order was not stored", () => {
    expect(formatSecurityEvidencePathRankTagLabel(null)).toBe("Rank was not stored.");
    expect(formatSecurityEvidencePathRankTagLabel(2)).toBe("Rank 2");
    expect(formatSecurityEvidencePathHopCalloutPrefix(null)).toBe("Hop order was not stored.");
    expect(formatSecurityEvidencePathHopCalloutPrefix(3)).toBe("Hop 3:");
  });

  it("does not prefix path rank onto the omitted rank sentence", () => {
    expect(formatSecurityEvidencePathRankLead(null, "Path rank")).toBe("Rank was not stored.");
    expect(formatSecurityEvidencePathRankLead(2, "Path rank")).toBe("Path rank 2");
    expect(formatSecurityEvidencePathRankLead(null, "rank")).toBe("Rank was not stored.");
    expect(formatSecurityEvidencePathRankLead(4, "rank")).toBe("rank 4");
  });

  it("names a hop when network edge control was not collected or verified", () => {
    expect(formatSecurityEvidencePathRelationshipLabel("network-edge-control-not-collected-or-unverified")).toBe(
      "Network edge control was not collected or verified. This is not a partial pass.",
    );
    expect(formatSecurityEvidencePathRelationshipLabel("network-edge-control-not-collected-or-unverified")).not.toMatch(/not recognized/i);
  });

  it("names a stored network edge control that allowed the hop", () => {
    expect(formatSecurityEvidencePathRelationshipLabel("network-edge-control-allowed")).toBe(
      "Network edge control allowed this hop. Observed traffic was not stored.",
    );
    expect(formatSecurityEvidencePathRelationshipLabel("network-edge-control-allowed")).not.toMatch(/not recognized/i);
    expect(formatSecurityEvidencePathRelationshipLabel("FutureRelationship")).toBe(
      "Relationship type FutureRelationship was not recognized.",
    );
  });
  it("names a hop when an NSG was not collected or associated", () => {
    expect(formatSecurityEvidencePathRelationshipLabel("nsg-not-collected-or-unassociated")).toBe(
      "NSG was not collected or associated with this hop. This is not a partial pass.",
    );
    expect(formatSecurityEvidencePathRelationshipLabel("nsg-not-collected-or-unassociated")).not.toMatch(/not recognized/i);
  });


  it("does not add a second period when the hop sentence already ends", () => {
    const narrative = formatSecurityEvidencePathHopNarrative(
      "Internet",
      "VM",
      "public-network-access",
      "ObservedFact",
    );

    expect(narrative).toBe(
      "Internet to VM by Public network hop. Observed traffic was not stored. Source: Read from collected evidence. Not observed traffic by itself.",
    );
    expect(narrative).not.toContain("..");
  });
  it("names a hop when DNS was not collected or verified", () => {
    expect(formatSecurityEvidencePathRelationshipLabel("dns-not-collected-or-unverified")).toBe(
      "DNS was not collected or verified. This is not a partial pass.",
    );
    expect(formatSecurityEvidencePathRelationshipLabel("dns-not-collected-or-unverified")).not.toMatch(/not recognized/i);
  });


  it("keeps one period when the provenance label has none", () => {
    expect(
      formatSecurityEvidencePathHopNarrative("Internet", "VM", "public-network-access", "DerivedFact"),
    ).toBe(
      "Internet to VM by Public network hop. Observed traffic was not stored. Source: Derived fact.",
    );
  });
  it("names a hop when a custom DNS resolver was not collected or verified", () => {
    expect(formatSecurityEvidencePathRelationshipLabel("custom-dns-resolver-not-collected-or-unverified")).toBe(
      "Custom DNS resolver was not collected or verified. This is not a partial pass.",
    );
    expect(formatSecurityEvidencePathRelationshipLabel("custom-dns-resolver-not-collected-or-unverified")).not.toMatch(/not recognized/i);
  });


  it("does not call a missing problem statement an evidence citation", () => {
    const summary = formatSecurityEvidencePathOmissionSummary([
      "Problem",
      "Weakest-hop reason",
      "Hop evidence",
    ]);

    expect(summary).toBe(
      "Not stored on this path: Problem, Weakest-hop reason, Hop evidence.",
    );
    expect(summary).not.toContain("Evidence citation");
  });

  it("does not prefix a dimension name the stored prose already starts with", () => {
    const line = formatSecurityEvidencePathDimensionLine(
      "Technical exposure",
      "Technical exposure 2.5 of 4 from network and path-kind signals.",
    );

    expect(line).toBe("Technical exposure 2.5 of 4 from network and path-kind signals.");
    expect(line).not.toContain("Technical exposure: Technical exposure");
  });

  it("keeps the dimension label when the stored prose uses other words", () => {
    expect(formatSecurityEvidencePathDimensionLine("Blast radius", "Wide.")).toBe("Blast radius: Wide.");
    expect(formatSecurityEvidencePathDimensionLine("Business consequence", "")).toBe(
      "Business consequence was not stored.",
    );
  });

  it("punctuates dimension prose omission copy that shares the dimension name prefix", () => {
    expect(
      formatSecurityEvidencePathDimensionLine(
        "Technical exposure",
        "Technical exposure prose was not stored",
      ),
    ).toBe("Technical exposure prose was not stored.");
  });

  it("punctuates dimension prose stored-empty copy that shares the dimension name prefix", () => {
    expect(
      formatSecurityEvidencePathDimensionLine(
        "Privilege depth",
        "Privilege depth prose was stored empty",
      ),
    ).toBe("Privilege depth prose was stored empty.");
  });

  it("does not prefix Confidence band onto stored-band dimension prose", () => {
    expect(formatSecurityEvidencePathDimensionLine(
      "Confidence band",
      "Stored band: Confirmed. Not observed traffic.",
    )).toBe("Stored band: Confirmed. Not observed traffic.");
    expect(formatSecurityEvidencePathDimensionLine(
      "Confidence band",
      "Stored band: Highly likely. Not a probability and not observed traffic.",
    )).not.toMatch(/Confidence band: Stored band:/);
  });

  it("does not prefix Confidence band onto hop-band dimension prose", () => {
    expect(formatSecurityEvidencePathDimensionLine(
      "Confidence band",
      "Highly likely. An observed flow was not stored.",
    )).toBe(
      "Stored band: Highly likely. Not a probability and not observed traffic.",
    );
    expect(formatSecurityEvidencePathDimensionLine(
      "Confidence band",
      "Probable. An observed flow was not stored.",
    )).toBe("Probable");
    expect(formatSecurityEvidencePathDimensionLine(
      "Confidence band",
      "Possible band caps rank.",
    )).toBe("Confidence band: Possible band caps rank.");
  });


  it("formats reader-facing provenance labels stored as the hop or routing field", () => {
    expect(formatSecurityEvidenceProvenanceKindLabel("Derived fact")).toBe("Derived fact");
    expect(formatSecurityEvidenceProvenanceKindLabel(
      "Read from collected evidence. Not observed traffic by itself.",
    )).toBe("Read from collected evidence. Not observed traffic by itself.");
    expect(explainSecurityEvidenceProvenanceKind("Derived fact")).toBe(
      "This hop was calculated from collected evidence. It is not a separately observed hop.",
    );
    expect(formatSecurityEvidencePathRoutingProvenanceKindLabel("Observed fact")).toBe("Observed fact");
  });

  it("names routing provenance without hop-traffic copy", () => {
    expect(formatSecurityEvidencePathRoutingProvenanceKindLabel("ObservedFact")).toBe("Observed fact");
    expect(formatSecurityEvidencePathRoutingProvenanceKindLabel("ObservedFact")).not.toMatch(/traffic/i);
    expect(formatSecurityEvidencePathRoutingProvenanceKindLabel("DerivedFact")).toBe("Derived fact");
    expect(formatSecurityEvidencePathRoutingProvenanceKindLabel(null)).toBe("Provenance kind was not stored.");
  });
  it("formats reader-facing routing role labels stored as the routing role field", () => {
    expect(formatSecurityEvidencePathRoutingRoleLabel("Business owner")).toBe("Business owner");
    expect(formatSecurityEvidencePathRoutingRoleLabel("Required approval")).toBe("Required approval");
  });

  it("formats reader-facing relationship labels stored as the edge type field", () => {
    expect(formatSecurityEvidencePathRelationshipLabel(
      "Role is assigned. Observed use was not stored.",
    )).toBe("Role is assigned. Observed use was not stored.");
    expect(formatSecurityEvidencePathRelationshipLabel(
      "Public network hop. Observed traffic was not stored.",
    )).toBe("Public network hop. Observed traffic was not stored.");
  });

  it("names routing roles and routing provenance regardless of stored casing", () => {
    expect(formatSecurityEvidencePathRoutingRoleLabel("remediator")).toBe("Remediator");
    expect(formatSecurityEvidencePathRoutingRoleLabel("businessowner")).toBe("Business owner");
    expect(formatSecurityEvidencePathRoutingRoleLabel("requiredapproval")).toBe("Required approval");
    expect(formatSecurityEvidencePathRoutingProvenanceKindLabel("observedfact")).toBe("Observed fact");
    expect(formatSecurityEvidencePathRoutingRoleLabel("remediator")).not.toMatch(/not recognized/i);
  });

  it("names a stored business-owner routing role", () => {
    expect(formatSecurityEvidencePathRoutingRoleLabel("BusinessOwner")).toBe("Business owner");
    expect(formatSecurityEvidencePathRoutingRoleLabel("BusinessOwner")).not.toBe("BusinessOwner");
  });


  it("treats stored routing-role omission sentences as missing role values", () => {
    expect(formatSecurityEvidencePathRoutingRoleLabel("")).toBe("Routing role was stored empty.");
    expect(formatSecurityEvidencePathRoutingRoleLabel("Routing role was not stored")).toBe(
      "Routing role was not stored.",
    );
    expect(formatSecurityEvidencePathRoutingRoleLabel("Routing role was stored empty.")).toBe(
      "Routing role was stored empty.",
    );
    expect(formatSecurityEvidencePathRoutingRoleLabel("Routing role was not stored")).not.toMatch(/not recognized/i);
  });

  it("maps confidence band status kinds when the API stored reader-facing band labels", () => {
    expect(securityEvidencePathConfidenceBandStatusKind("Highly likely")).toBe("ready");
    expect(
      securityEvidencePathConfidenceBandStatusKind(
        "Stored band: Highly likely. Not a probability and not observed traffic.",
      ),
    ).toBe("ready");
    expect(securityEvidencePathConfidenceBandStatusKind("Insufficient evidence")).toBe("needs-attention");
  });

  it("names the other stored routing roles and keeps a missing role", () => {
    expect(formatSecurityEvidencePathRoutingRoleLabel("TechnicalOwner")).toBe("Technical owner");
    expect(formatSecurityEvidencePathRoutingRoleLabel("SecurityOwner")).toBe("Security owner");
    expect(formatSecurityEvidencePathRoutingRoleLabel("Remediator")).toBe("Remediator");
    expect(formatSecurityEvidencePathRoutingRoleLabel("VerificationOwner")).toBe("Verification owner");
    expect(formatSecurityEvidencePathRoutingRoleLabel("RequiredApproval")).toBe("Required approval");
    expect(formatSecurityEvidencePathRoutingRoleLabel("Routing role was not stored.")).toBe(
      "Routing role was not stored.",
    );
    expect(formatSecurityEvidencePathRoutingRoleLabel("FutureRole")).toBe("Routing role was not recognized.");
  });
});
