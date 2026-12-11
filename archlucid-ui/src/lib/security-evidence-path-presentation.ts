import type { EnterpriseStatusKind } from "@/lib/design-tokens";
import { BUYER_TRAIL_RELATIONSHIP_NOT_STORED_LABEL } from "@/lib/graph-buyer-trail-relationship-copy";
import {
  SECURITY_EVIDENCE_PATH_HOP_ORDER_NOT_STORED,
  SECURITY_EVIDENCE_PATH_RELATIONSHIP_TYPE_NOT_STORED,
} from "@/lib/security-evidence-path-types";

function securityEvidencePathOmissionKey(text: string): string {
  const trimmed = text.trim();

  if (trimmed.endsWith(".")) {
    return trimmed.slice(0, -1);
  }

  return trimmed;
}

/** Trimmed stored text, or the omission sentence when absent or whitespace-only. */
export function securityEvidencePathStoredText(
  value: string | null | undefined,
  omissionLabel: string,
): string {
  const trimmed = value?.trim() ?? "";

  if (trimmed.length === 0) {
    return omissionLabel;
  }

  if (securityEvidencePathOmissionKey(trimmed) === securityEvidencePathOmissionKey(omissionLabel)) {
    return omissionLabel;
  }

  return trimmed;
}

export function isSecurityEvidenceStoredFieldOmission(value: string): boolean {
  const trimmed = value.trim();

  return (
    trimmed.endsWith(" was not stored.") || trimmed.endsWith(" was not stored")
    || trimmed.endsWith(" was stored empty.") || trimmed.endsWith(" was stored empty")
  );
}

/** Punctuate single-sentence stored honesty copy echoed without a period. */
export function normalizeSecurityEvidenceStoredHonestyCopy(value: string): string {
  const trimmed = value.trim();

  if (isSecurityEvidenceStoredFieldOmission(trimmed) && !trimmed.includes(". ")) {
    return finishStoredSentence(trimmed);
  }

  return trimmed;
}

function isSingleSentenceRankDimensionHonestyCopy(trimmed: string): boolean {
  return isSecurityEvidenceStoredFieldOmission(trimmed) && !trimmed.includes(". ");
}

/** Reader-facing rank order — numeric when stored, otherwise one omission label. */
export function formatSecurityEvidencePathRankOrderDisplay(rankOrder: number | null | undefined): string {
  if (
    rankOrder === null
    || rankOrder === undefined
    || !Number.isFinite(rankOrder)
    || rankOrder < 0
  ) {
    return "Rank was not stored.";
  }

  return String(rankOrder);
}

export function formatSecurityEvidencePathRankTagLabel(rankOrder: number | null | undefined): string {
  const display = formatSecurityEvidencePathRankOrderDisplay(rankOrder);

  // The omission sentence already starts with Rank.
  if (display === "Rank was not stored.") {
    return display;
  }

  return `Rank ${display}`;
}

export function formatSecurityEvidencePathRankLead(
  rankOrder: number | null | undefined,
  storedPrefix: string,
): string {
  const display = formatSecurityEvidencePathRankOrderDisplay(rankOrder);

  // The omission sentence already names the rank. A prefix repeats that word.
  if (display === "Rank was not stored.") {
    return display;
  }

  return `${storedPrefix} ${display}`;
}

export function formatSecurityEvidencePathHopCalloutPrefix(hopOrdinal: number | null | undefined): string {
  const display = formatSecurityEvidencePathHopOrdinalDisplay(hopOrdinal);

  // The omission sentence already starts with Hop.
  if (display === SECURITY_EVIDENCE_PATH_HOP_ORDER_NOT_STORED) {
    return display;
  }

  return `Hop ${display}:`;
}

/** Reader-facing hop order cell — numeric when stored, otherwise one omission label. */
export function formatSecurityEvidencePathHopOrdinalDisplay(hopOrdinal: number | null | undefined): string {
  if (
    hopOrdinal === null
    || hopOrdinal === undefined
    || !Number.isFinite(hopOrdinal)
    || hopOrdinal < 0
  ) {
    return SECURITY_EVIDENCE_PATH_HOP_ORDER_NOT_STORED;
  }

  return String(hopOrdinal);
}

type ParsedSecurityEvidencePathConfidenceBand = {
  readonly trimmed: string;
  readonly isMissing: boolean;
  readonly isStoredEmpty: boolean;
};

function parseSecurityEvidencePathConfidenceBand(
  band: string | null | undefined,
): ParsedSecurityEvidencePathConfidenceBand {
  if (band === null || band === undefined) {
    return { trimmed: "", isMissing: true, isStoredEmpty: false };
  }

  const trimmed = band.trim();

  if (trimmed.length === 0) {
    return { trimmed: "", isMissing: false, isStoredEmpty: true };
  }

  if (
    trimmed === "Confidence band was not stored."
    || trimmed === "Confidence band was not stored"
  ) {
    return { trimmed: "", isMissing: true, isStoredEmpty: false };
  }

  if (
    trimmed === "Confidence band was stored empty."
    || trimmed === "Confidence band was stored empty"
  ) {
    return { trimmed: "", isMissing: false, isStoredEmpty: true };
  }

  return { trimmed, isMissing: false, isStoredEmpty: false };
}

const SECURITY_EVIDENCE_PATH_HOP_BAND_OBSERVED_FLOW_TAIL =
  "An observed flow was not stored." as const;

function normalizeSecurityEvidencePathStoredConfidenceBand(trimmed: string): string {
  if (!trimmed.endsWith(SECURITY_EVIDENCE_PATH_HOP_BAND_OBSERVED_FLOW_TAIL)) {
    return trimmed;
  }

  let core = trimmed.slice(
    0,
    trimmed.length - SECURITY_EVIDENCE_PATH_HOP_BAND_OBSERVED_FLOW_TAIL.length,
  ).trimEnd();

  // Stored-band prose ends with a period. Short hop labels such as Possible. end with one too.
  if (core.endsWith(".") && !core.startsWith("Stored band:")) {
    core = core.slice(0, -1).trimEnd();
  }

  return core;
}

const PATH_CONFIDENCE_BAND_LABELS: Readonly<Record<string, string>> = {
  Confirmed: "Confirmed",
  HighlyLikely: "Highly likely",
  Probable: "Probable",
  Possible: "Possible",
  InsufficientEvidence: "Insufficient evidence",
};

const PROVENANCE_KIND_LABELS: Readonly<Record<string, string>> = {
  ObservedFact: "Read from collected evidence. Not observed traffic by itself.",
  DerivedFact: "Derived fact",
  DeterministicInference: "Deterministic inference",
  AiInference: "AI inference",
  HumanAssertion: "Human assertion",
};

const PATH_KIND_LABELS: Readonly<Record<string, string>> = {
  IntendedReachability: "Intended reachability. Observed reachability was not stored.",
  Privilege: "Privilege",
  CapabilityToFlow: "May access. Observed use was not stored.",
  SharedControlBlastRadius: "Shared control blast radius",
  ToxicCombination: "Toxic combination",
  FourRealityDrift: "Four-reality drift",
};

export function formatSecurityEvidencePathKindLabel(kind: string | null | undefined): string {
  if (kind === null || kind === undefined) {
    return "Path kind was not stored.";
  }

  const trimmed = kind.trim();

  if (trimmed.length === 0) {
    return "Path kind was stored empty.";
  }

  if (
    trimmed === "Path kind was not stored."
    || trimmed === "Path kind was not stored"
  ) {
    return "Path kind was not stored.";
  }

  if (
    trimmed === "Path kind was stored empty."
    || trimmed === "Path kind was stored empty"
  ) {
    return "Path kind was stored empty.";
  }

  const lowerKind = trimmed.toLowerCase();

  for (const label of Object.values(PATH_KIND_LABELS)) {
    if (label.toLowerCase() === lowerKind) {
      return label;
    }
  }

  for (const label of Object.values(PATH_KIND_LABELS)) {
    const firstSentence = label.split(".")[0]?.trim() ?? label;

    if (firstSentence.toLowerCase() === lowerKind) {
      return label;
    }
  }



  const mapped = resolveCatalogMappedLabel(PATH_KIND_LABELS, trimmed);

  if (mapped !== undefined) {
    return mapped;
  }

  return "Path kind was not recognized.";
}

function resolveSecurityEvidencePathKindCatalogKey(trimmed: string): string {
  const lower = trimmed.toLowerCase();

  for (const key of Object.keys(PATH_KIND_LABELS)) {
    if (key.toLowerCase() === lower) {
      return key;
    }
  }

  if (lower === "reachabilitypath") {
    return "IntendedReachability";
  }

  if (lower === "privilegepath" || lower === "privilegeescalationpath") {
    return "Privilege";
  }

  for (const [key, label] of Object.entries(PATH_KIND_LABELS)) {
    if (label.toLowerCase() === lower) {
      return "";
    }
  }

  for (const [key, label] of Object.entries(PATH_KIND_LABELS)) {
    const firstSentence = label.split(".")[0]?.trim() ?? label;

    if (firstSentence.toLowerCase() === lower) {
      return key;
    }
  }

  const mapped = resolveCatalogMappedLabel(PATH_KIND_LABELS, trimmed);

  if (mapped !== undefined) {
    for (const [key, label] of Object.entries(PATH_KIND_LABELS)) {
      if (label === mapped && trimmed.toLowerCase() !== label.toLowerCase()) {
        return key;
      }
    }
  }

  return "";
}

export function securityEvidencePathKindCode(kind: string | null | undefined): string {
  if (kind === null || kind === undefined) {
    return "";
  }

  const trimmed = kind.trim();

  if (trimmed.length === 0) {
    return "";
  }

  if (
    trimmed === "Path kind was not stored."
    || trimmed === "Path kind was not stored"
    || trimmed === "Path kind was stored empty."
    || trimmed === "Path kind was stored empty"
  ) {
    return "";
  }

  return resolveSecurityEvidencePathKindCatalogKey(trimmed);
}

export function securityEvidencePathConfidenceBandCode(band: string): string {
  const parsed = parseSecurityEvidencePathConfidenceBand(band);

  if (parsed.isMissing || parsed.isStoredEmpty) {
    return "";
  }

  if (
    parsed.trimmed === "Confidence band was not recognized."
    || parsed.trimmed === "Confidence band was not recognized"
  ) {
    return "";
  }

  const bandKey = resolveSecurityEvidencePathConfidenceBandStatusKey(parsed.trimmed);

  for (const key of Object.keys(PATH_CONFIDENCE_BAND_LABELS)) {
    if (key.toLowerCase() === bandKey) {
      return key;
    }
  }

  return "";
}

export function isInsufficientEvidencePathConfidenceBand(band: string): boolean {
  const parsed = parseSecurityEvidencePathConfidenceBand(band);

  if (parsed.isMissing || parsed.isStoredEmpty) {
    return false;
  }

  const bandText = normalizeSecurityEvidencePathStoredConfidenceBand(parsed.trimmed);
  const normalized = bandText.toLowerCase().replace(/\s+/g, "");

  if (normalized === "insufficientevidence") {
    return true;
  }

  return (
    resolveCatalogMappedLabel(PATH_CONFIDENCE_BAND_LABELS, bandText)
    === PATH_CONFIDENCE_BAND_LABELS.InsufficientEvidence
  );
}


function isSecurityEvidencePathConfidenceBandKnownForRemediationView(trimmed: string): boolean {
  trimmed = normalizeSecurityEvidencePathStoredConfidenceBand(trimmed);

  if (resolveCatalogMappedLabel(PATH_CONFIDENCE_BAND_LABELS, trimmed) !== undefined) {
    return true;
  }

  const lower = trimmed.toLowerCase();

  for (const label of Object.values(PATH_CONFIDENCE_BAND_LABELS)) {
    if (label.toLowerCase() === lower) {
      return true;
    }
  }

  if (
    trimmed === "Stored band: Confirmed. Not observed traffic."
    || trimmed === "Stored band: Highly likely. Not a probability and not observed traffic."
  ) {
    return true;
  }

  const normalized = lower.replace(/\s+/g, "");

  return (
    normalized === "confirmed"
    || normalized === "highlylikely"
    || normalized === "probable"
    || normalized === "possible"
    || normalized === "insufficientevidence"
  );
}

export function isSecurityEvidencePathConfidenceBandAbsent(band: string | null | undefined): boolean {
  if (band !== null && band !== undefined && isInsufficientEvidencePathConfidenceBand(band)) {
    return false;
  }

  const parsed = parseSecurityEvidencePathConfidenceBand(band);

  if (parsed.isMissing || parsed.isStoredEmpty) {
    return true;
  }

  if (
    parsed.trimmed === "Confidence band was not recognized."
    || parsed.trimmed === "Confidence band was not recognized"
  ) {
    return true;
  }

  return !isSecurityEvidencePathConfidenceBandKnownForRemediationView(parsed.trimmed);
}

export function formatSecurityEvidencePathConfidenceBandLabel(band: string | null | undefined): string {
  const parsed = parseSecurityEvidencePathConfidenceBand(band);

  if (parsed.isMissing) {
    return "Confidence band was not stored.";
  }

  if (parsed.isStoredEmpty) {
    return "Confidence band was stored empty.";
  }

  const trimmed = normalizeSecurityEvidencePathStoredConfidenceBand(parsed.trimmed);

  if (
    trimmed === "Stored band: Confirmed. Not observed traffic."
    || trimmed === "Stored band: Highly likely. Not a probability and not observed traffic."
  ) {
    return trimmed;
  }

  const bandKey = resolveSecurityEvidencePathConfidenceBandStatusKey(trimmed);

  if (bandKey === "confirmed") {
    return "Stored band: Confirmed. Not observed traffic.";
  }

  if (bandKey === "highlylikely") {
    return "Stored band: Highly likely. Not a probability and not observed traffic.";
  }

  for (const [key, label] of Object.entries(PATH_CONFIDENCE_BAND_LABELS)) {
    if (key.toLowerCase() === bandKey) {
      return label;
    }
  }

  return "Confidence band was not recognized.";
}

export function formatSecurityEvidencePathHopBandMeaning(band: string | null | undefined): string | null {
  const label = formatSecurityEvidencePathConfidenceBandLabel(band);

  if (
    label === "Confidence band was not stored."
    || label === "Confidence band was stored empty."
    || label === "Confidence band was not recognized."
  ) {
    return null;
  }

  // Short bands such as Probable have no period. The next sentence needs one.
  const separator = label.endsWith(".") ? " " : ". ";

  return `${label}${separator}An observed flow was not stored.`;
}

export function formatSecurityEvidencePathConfidenceWhyMessage(
  band: string | null | undefined,
): string | null {
  const parsed = parseSecurityEvidencePathConfidenceBand(band);

  if (parsed.isMissing || parsed.isStoredEmpty) {
    return null;
  }

  const bandKey = resolveSecurityEvidencePathConfidenceBandStatusKey(parsed.trimmed);

  if (bandKey === "insufficientevidence") {
    return "This result stays open because the cited evidence does not support a stronger band.";
  }

  if (bandKey === "possible") {
    return `Stored confidence band is ${formatSecurityEvidencePathConfidenceBandLabel(band)}. An observed flow was not stored.`;
  }

  return null;
}

function formatSecurityEvidencePathConfidenceBandCapNoun(band: string | null | undefined): string {
  const parsed = parseSecurityEvidencePathConfidenceBand(band);

  if (parsed.isMissing) {
    return "not stored";
  }

  if (parsed.isStoredEmpty) {
    return "stored empty";
  }

  const bandKey = resolveSecurityEvidencePathConfidenceBandStatusKey(parsed.trimmed);

  for (const [key, label] of Object.entries(PATH_CONFIDENCE_BAND_LABELS)) {
    if (key.toLowerCase() === bandKey) {
      return label;
    }
  }

  return "not recognized";
}

export function formatSecurityEvidencePathWeakestHopCapLine(
  pathBand: string | null | undefined,
  hopOrdinal: number | null | undefined,
  hopBand: string | null | undefined,
): string {
  const pathLabel = formatSecurityEvidencePathConfidenceBandCapNoun(pathBand);
  const hopLabel = formatSecurityEvidencePathConfidenceBandCapNoun(hopBand);
  const ordinal = formatSecurityEvidencePathHopOrdinalDisplay(hopOrdinal);

  return `Path band ${pathLabel} is capped by weakest hop ${ordinal} (${hopLabel}). Stronger path bands are not claimed.`;
}

export function formatSecurityEvidenceProvenanceKindLabel(kind: string | null | undefined): string {
  if (kind === null || kind === undefined) {
    return "Provenance kind was not stored.";
  }

  const trimmed = kind.trim();

  if (trimmed.length === 0) {
    return "Provenance kind was stored empty.";
  }

  if (
    trimmed === "Provenance kind was not stored."
    || trimmed === "Provenance kind was not stored"
  ) {
    return "Provenance kind was not stored.";
  }

  if (
    trimmed === "Provenance kind was stored empty."
    || trimmed === "Provenance kind was stored empty"
  ) {
    return "Provenance kind was stored empty.";
  }

  return resolveCatalogStoredDisplayLabel(PROVENANCE_KIND_LABELS, trimmed) ?? "Provenance kind was not recognized.";
}

const PATH_RELATIONSHIP_LABELS: Readonly<Record<string, string>> = {
  RoleAssignment: "Role is assigned. Observed use was not stored.",
  CAN_READ: "Role allows read. This is not observed use.",
  HAS_ROLE: "Role is assigned. Observed use was not stored.",
  CAN_GRANT_ROLE: "Role can grant role. This is not observed use.",
  CAN_CONTROL_CODE: "Role can control code. This is not an observed deployment.",
  CAN_ADD_CREDENTIAL: "Role can add credential. This is not observed use.",
  CAN_WRITE: "Role allows write. This is not observed use.",
  USES_IDENTITY: "Identity is assigned. Use of that identity was not stored.",
  CAN_ASSUME: "May assume this identity. An assumption was not observed.",
  FEDERATES_AS: "Federated credential is configured. This is not an observed sign-in.",
  CAN_REACH: "Reachable target was stored. Observed reachability was not stored.",
  MAY_ACCESS: "Authorization may allow access. Observed use was not stored.",
  ROUTES_TO: "Route was stored. Observed traffic was not stored.",
  EXPOSES: "Exposure target was stored. A public IP attachment was not stored.",
  CONNECTS_TO: "Connection was stored. Observed traffic was not stored.",
  DEPENDS_ON: "Dependency was stored. Observed use was not stored.",
  PROTECTS: "Protection link was stored. Observed protection was not stored.",
  APPLIES_TO: "Applies-to link was stored. Enforcement was not observed.",
  PEERS_WITH: "A remote network id was stored. Peering state was not stored.",
  CONTAINS: "Contained in the inventory layout. This is not an observed dependency.",
  CONTAINS_RESOURCE: "Contained in the inventory layout. This is not an observed dependency.",
  RELATES_TO: "A relates-to link was stored. A more specific relationship was not stored.",
  "unknown-role-actions": "Role actions were not on the data-plane map. Observed use was not stored.",
  MEMBER_OF: "Group membership was stored. Observed use of that membership was not stored.",
  PossibleMovement: "Possible movement. An observed move was not stored.",
  UnrestrictedEgress: "Declared NSG allow. Observed egress was not stored.",
  InsufficientEvidenceEgress: "Egress was not stored as verified. This is not a partial pass.",
  SharedControlFanOut: "Shared control fan-out. This line is not one observed path.",
  PublicNetworkAccess: "Public network hop. Observed traffic was not stored.",
  // Stored hops use these edge-type strings. The PascalCase keys above are the same relationships.
  "public-network-access": "Public network hop. Observed traffic was not stored.",
  "possible-movement": "Possible movement. An observed move was not stored.",
  "unrestricted-egress": "Declared NSG allow. Observed egress was not stored.",
  "shared-control-fan-out": "Shared control fan-out. This line is not one observed path.",
  "egress-not-collected-or-unverified": "Egress was not stored as verified. This is not a partial pass.",
  // The drift materializer stores this edge type on the terminal hop.
  "four-reality-drift": "Four-reality drift. This hop is the stored widening of public access.",
  // Reachability materializer stores this when a network edge control allows the hop.
  "network-edge-control-allowed": "Network edge control allowed this hop. Observed traffic was not stored.",
  // Reachability materializer stores this when edge controls were not collected or verified.
  "network-edge-control-not-collected-or-unverified":
    "Network edge control was not collected or verified. This is not a partial pass.",  // Reachability materializer stores this when NSG association was not collected.
  "nsg-not-collected-or-unassociated":
    "NSG was not collected or associated with this hop. This is not a partial pass.",
  // Reachability materializer stores this when DNS was not collected or verified.
  "dns-not-collected-or-unverified":
    "DNS was not collected or verified. This is not a partial pass.",
  // Reachability stores this when a custom VNet DNS resolver was not collected.
  "custom-dns-resolver-not-collected-or-unverified":
    "Custom DNS resolver was not collected or verified. This is not a partial pass.",
};

function finishStoredSentence(label: string): string {
  if (label.endsWith(".")) {
    return label;
  }

  return `${label}.`;
}

export function formatSecurityEvidencePathHopNarrative(
  fromName: string,
  toName: string,
  edgeType: string | null | undefined,
  provenanceKind: string | null | undefined,
): string {
  const relationship = finishStoredSentence(formatSecurityEvidencePathRelationshipLabel(edgeType));
  const provenance = finishStoredSentence(formatSecurityEvidenceProvenanceKindLabel(provenanceKind));

  // The stored labels already end with a period. Another period reads as a blank sentence.
  return `${fromName} to ${toName} by ${relationship} Source: ${provenance}`;
}



const ROUTING_ROLE_LABELS: Readonly<Record<string, string>> = {
  BusinessOwner: "Business owner",
  TechnicalOwner: "Technical owner",
  SecurityOwner: "Security owner",
  Remediator: "Remediator",
  VerificationOwner: "Verification owner",
  RequiredApproval: "Required approval",
};

export function formatSecurityEvidencePathRoutingRoleLabel(role: string | null | undefined): string {
  if (role === null || role === undefined) {
    return "Routing role was not stored.";
  }

  const trimmed = role.trim();

  if (trimmed.length === 0) {
    return "Routing role was stored empty.";
  }

  if (
    trimmed === "Routing role was not stored."
    || trimmed === "Routing role was not stored"
  ) {
    return "Routing role was not stored.";
  }

  if (
    trimmed === "Routing role was stored empty."
    || trimmed === "Routing role was stored empty"
  ) {
    return "Routing role was stored empty.";
  }

  // The routing row stores the enum name. The role column needs the words.
  return resolveCatalogStoredDisplayLabel(ROUTING_ROLE_LABELS, trimmed) ?? "Routing role was not recognized.";
}
const ROUTING_PROVENANCE_KIND_LABELS: Readonly<Record<string, string>> = {
  ObservedFact: "Observed fact",
  DerivedFact: "Derived fact",
  DeterministicInference: "Deterministic inference",
  AiInference: "AI inference",
  HumanAssertion: "Human assertion",
};

export function formatSecurityEvidencePathRoutingProvenanceKindLabel(kind: string | null | undefined): string {
  if (kind === null || kind === undefined) {
    return "Provenance kind was not stored.";
  }

  const trimmed = kind.trim();

  if (trimmed.length === 0) {
    return "Provenance kind was stored empty.";
  }

  if (
    trimmed === "Provenance kind was not stored."
    || trimmed === "Provenance kind was not stored"
  ) {
    return "Provenance kind was not stored.";
  }

  if (
    trimmed === "Provenance kind was stored empty."
    || trimmed === "Provenance kind was stored empty"
  ) {
    return "Provenance kind was stored empty.";
  }

  // Routing cites are not hops. The hop label talks about traffic; this column does not.
  return resolveCatalogStoredDisplayLabel(ROUTING_PROVENANCE_KIND_LABELS, trimmed) ?? "Provenance kind was not recognized.";
}

export function formatSecurityEvidencePathDimensionLine(label: string, value: string): string {
  const trimmed = value.trim();

  if (trimmed.length === 0) {
    return `${label} was not stored.`;
  }

  if (isSingleSentenceRankDimensionHonestyCopy(trimmed)) {
    return finishStoredSentence(trimmed);
  }

  // Stored rank prose already starts with this name. A label in front repeats it.
  if (trimmed.startsWith(label)) {
    return trimmed;
  }

  // Stored confidence bands may persist the hop-band label sentence instead of the dimension name.
  if (trimmed.startsWith("Stored band:")) {
    return trimmed;
  }

  if (label === "Confidence band") {
    const bandLabel = formatSecurityEvidencePathConfidenceBandLabel(trimmed);

    if (
      bandLabel !== "Confidence band was not recognized."
      && bandLabel !== "Confidence band was not stored."
      && bandLabel !== "Confidence band was stored empty."
    ) {
      return bandLabel;
    }
  }

  return `${label}: ${trimmed}`;
}


function resolveCatalogStoredDisplayLabel(
  labels: Readonly<Record<string, string>>,
  trimmed: string,
): string | undefined {
  const mapped = resolveCatalogMappedLabel(labels, trimmed);

  if (mapped !== undefined) {
    return mapped;
  }

  const lower = trimmed.toLowerCase();

  for (const label of Object.values(labels)) {
    if (label.toLowerCase() === lower) {
      return label;
    }
  }

  for (const label of Object.values(labels)) {
    const firstSentence = label.split(".")[0]?.trim() ?? label;

    if (firstSentence.toLowerCase() === lower) {
      return label;
    }
  }

  return undefined;
}

function resolveCatalogMappedLabel(
  labels: Readonly<Record<string, string>>,
  trimmed: string,
): string | undefined {
  const direct = labels[trimmed];

  if (direct !== undefined) {
    return direct;
  }

  const lower = trimmed.toLowerCase();

  for (const key of Object.keys(labels)) {
    if (key.toLowerCase() === lower) {
      return labels[key];
    }
  }

  return undefined;
}

function resolvePathRelationshipMappedLabel(trimmed: string): string | undefined {
  return resolveCatalogStoredDisplayLabel(PATH_RELATIONSHIP_LABELS, trimmed);
}

export function formatSecurityEvidencePathOmissionSummary(labels: readonly string[]): string {
  // A missing problem statement is not an evidence citation.
  return `Not stored on this path: ${labels.join(", ")}.`;
}
export function formatSecurityEvidencePathRelationshipLabel(edgeType: string | null | undefined): string {
  if (edgeType === null || edgeType === undefined) {
    return SECURITY_EVIDENCE_PATH_RELATIONSHIP_TYPE_NOT_STORED;
  }

  const trimmed = edgeType.trim();

  if (trimmed.length === 0) {
    return SECURITY_EVIDENCE_PATH_RELATIONSHIP_TYPE_NOT_STORED;
  }

  if (
    trimmed === SECURITY_EVIDENCE_PATH_RELATIONSHIP_TYPE_NOT_STORED
    || trimmed === "Relationship type was not stored"
    || trimmed === BUYER_TRAIL_RELATIONSHIP_NOT_STORED_LABEL
    || trimmed === "Relationship was not stored"
  ) {
    return SECURITY_EVIDENCE_PATH_RELATIONSHIP_TYPE_NOT_STORED;
  }

  if (
    trimmed === "Relationship type was stored empty."
    || trimmed === "Relationship type was stored empty"
  ) {
    return "Relationship type was stored empty.";
  }

  const mapped = resolvePathRelationshipMappedLabel(trimmed);

  if (mapped !== undefined) {
    return mapped;
  }

  return `Relationship type ${trimmed} was not recognized.`;
}

const PROVENANCE_KIND_MEANINGS: Readonly<Record<string, string>> = {
  ObservedFact: "This hop was read from collected evidence.",
  DerivedFact: "This hop was calculated from collected evidence. It is not a separately observed hop.",
  DeterministicInference: "A fixed rule produced this hop.",
  AiInference: "A model proposed this hop. It is not an observed fact.",
  HumanAssertion: "A person recorded this hop.",
};

export function explainSecurityEvidenceProvenanceKind(kind: string | null | undefined): string | null {
  const trimmed = kind?.trim() ?? "";
  if (trimmed.length === 0) {
    return null;
  }

  const displayLabel = resolveCatalogStoredDisplayLabel(PROVENANCE_KIND_LABELS, trimmed);

  if (displayLabel !== undefined) {
    for (const [key, label] of Object.entries(PROVENANCE_KIND_LABELS)) {
      if (label === displayLabel) {
        return PROVENANCE_KIND_MEANINGS[key] ?? null;
      }
    }
  }

  return resolveCatalogMappedLabel(PROVENANCE_KIND_MEANINGS, trimmed) ?? null;
}


function resolveSecurityEvidencePathConfidenceBandStatusKey(trimmed: string): string {
  trimmed = normalizeSecurityEvidencePathStoredConfidenceBand(trimmed);

  if (trimmed === "Stored band: Confirmed. Not observed traffic.") {
    return "confirmed";
  }

  if (trimmed === "Stored band: Highly likely. Not a probability and not observed traffic.") {
    return "highlylikely";
  }

  for (const label of Object.values(PATH_CONFIDENCE_BAND_LABELS)) {
    if (label.toLowerCase() === trimmed.toLowerCase()) {
      for (const [key, value] of Object.entries(PATH_CONFIDENCE_BAND_LABELS)) {
        if (value === label) {
          return key.toLowerCase();
        }
      }
    }
  }

  const mapped = resolveCatalogMappedLabel(PATH_CONFIDENCE_BAND_LABELS, trimmed);

  if (mapped !== undefined) {
    for (const [key, value] of Object.entries(PATH_CONFIDENCE_BAND_LABELS)) {
      if (value === mapped) {
        return key.toLowerCase();
      }
    }
  }

  return trimmed.toLowerCase().replace(/\s+/g, "");
}

export function securityEvidencePathConfidenceBandStatusKind(
  band: string | null | undefined,
): EnterpriseStatusKind {
  const parsed = parseSecurityEvidencePathConfidenceBand(band);

  if (parsed.isMissing || parsed.isStoredEmpty) {
    return "neutral";
  }

  const bandKey = resolveSecurityEvidencePathConfidenceBandStatusKey(parsed.trimmed);

  if (bandKey === "confirmed" || bandKey === "highlylikely") {
    return "ready";
  }

  if (bandKey === "probable") {
    return "in-progress";
  }

  if (bandKey === "possible" || bandKey === "insufficientevidence") {
    return "needs-attention";
  }

  return "neutral";
}
