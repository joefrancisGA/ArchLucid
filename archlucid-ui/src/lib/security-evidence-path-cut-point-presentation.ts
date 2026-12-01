import type { SecurityEvidencePathCutPoint } from "@/lib/security-evidence-path-types";
import { securityEvidencePathHopNodeName } from "@/lib/security-evidence-path-types";

export const SECURITY_EVIDENCE_PATH_CUT_KIND_NOT_STORED = "Cut kind was not stored." as const;

export const SECURITY_EVIDENCE_PATH_CUT_ENDPOINT_PAIR_NOT_STORED =
  "Cut endpoints were not stored." as const;

export const SECURITY_EVIDENCE_PATH_CUT_SOURCE_ENDPOINT_NOT_STORED =
  "Source endpoint was not stored." as const;

export const SECURITY_EVIDENCE_PATH_CUT_DESTINATION_ENDPOINT_NOT_STORED =
  "Destination endpoint was not stored." as const;

function formatSecurityEvidenceCutEndpointLabel(
  label: string | null | undefined,
  endpointNotStored: string,
): string {
  const trimmed = label?.trim() ?? "";

  if (trimmed.length === 0) {
    return "";
  }

  const omissionNormalized = normalizeSecurityEvidenceCutEndpointDisplay(trimmed, endpointNotStored);

  if (omissionNormalized !== trimmed) {
    return omissionNormalized;
  }

  return securityEvidencePathHopNodeName(trimmed);
}

function normalizeSecurityEvidenceCutEndpointDisplay(label: string, notStored: string): string {
  const trimmed = label.trim();

  if (trimmed.length === 0) {
    return "";
  }

  const unpunctuated = notStored.endsWith(".") ? notStored.slice(0, -1) : notStored;

  if (trimmed === notStored || trimmed === unpunctuated) {
    return notStored;
  }

  return trimmed;
}

/** Reader-facing `from → to` suffix for cut points and inspect lists. */
export function formatSecurityEvidencePathCutEndpointSuffix(
  fromNodeLabel: string | null | undefined,
  toNodeLabel: string | null | undefined,
): string {
  const fromLabel = formatSecurityEvidenceCutEndpointLabel(
    fromNodeLabel,
    SECURITY_EVIDENCE_PATH_CUT_SOURCE_ENDPOINT_NOT_STORED,
  );
  const toLabel = formatSecurityEvidenceCutEndpointLabel(
    toNodeLabel,
    SECURITY_EVIDENCE_PATH_CUT_DESTINATION_ENDPOINT_NOT_STORED,
  );

  if (fromLabel.length === 0 && toLabel.length === 0) {
    return ` · ${SECURITY_EVIDENCE_PATH_CUT_ENDPOINT_PAIR_NOT_STORED}`;
  }

  if (fromLabel.length === 0) {
    return ` · ${SECURITY_EVIDENCE_PATH_CUT_SOURCE_ENDPOINT_NOT_STORED} → ${toLabel}`;
  }

  if (toLabel.length === 0) {
    return ` · ${fromLabel} → ${SECURITY_EVIDENCE_PATH_CUT_DESTINATION_ENDPOINT_NOT_STORED}`;
  }

  return ` · ${fromLabel} → ${toLabel}`;
}

const CUT_KIND_LABELS: Readonly<Record<string, string>> = {
  Node: "Resource cut",
  Edge: "Relationship cut",
};

function resolveCutKindLabel(trimmed: string): string | undefined {
  const direct = CUT_KIND_LABELS[trimmed];

  if (direct !== undefined) {
    return direct;
  }

  const lower = trimmed.toLowerCase();

  for (const key of Object.keys(CUT_KIND_LABELS)) {
    if (key.toLowerCase() === lower) {
      return CUT_KIND_LABELS[key];
    }
  }

  for (const label of Object.values(CUT_KIND_LABELS)) {
    if (label.toLowerCase() === lower) {
      return label;
    }
  }

  for (const label of Object.values(CUT_KIND_LABELS)) {
    const firstWord = label.split(" ")[0]?.trim().toLowerCase() ?? "";

    if (firstWord.length > 0 && lower === firstWord) {
      return label;
    }
  }

  return undefined;
}

function formatStoredCutKindLabel(cutKind: string): string {
  const trimmed = cutKind.trim();

  if (trimmed.length === 0) {
    return SECURITY_EVIDENCE_PATH_CUT_KIND_NOT_STORED;
  }

  if (
    trimmed === SECURITY_EVIDENCE_PATH_CUT_KIND_NOT_STORED
    || trimmed === "Cut kind was not stored"
  ) {
    return SECURITY_EVIDENCE_PATH_CUT_KIND_NOT_STORED;
  }

  if (
    trimmed === "Cut kind was stored empty."
    || trimmed === "Cut kind was stored empty"
  ) {
    return "Cut kind was stored empty.";
  }

  const mapped = resolveCutKindLabel(trimmed);

  if (mapped !== undefined) {
    return mapped;
  }

  // The API stores the enum name. Node and Edge are not reviewer words.
  return trimmed;
}

export function formatCutPointHeadline(cutPoint: SecurityEvidencePathCutPoint): string {
  const cutKindLabel = formatStoredCutKindLabel(cutPoint.cutKind);
  const fromLabel = formatSecurityEvidenceCutEndpointLabel(
    cutPoint.fromNodeLabel,
    SECURITY_EVIDENCE_PATH_CUT_SOURCE_ENDPOINT_NOT_STORED,
  );
  const toLabel = formatSecurityEvidenceCutEndpointLabel(
    cutPoint.toNodeLabel,
    SECURITY_EVIDENCE_PATH_CUT_DESTINATION_ENDPOINT_NOT_STORED,
  );

  if (fromLabel.length === 0 && toLabel.length === 0) {
    return `${cutKindLabel} · ${SECURITY_EVIDENCE_PATH_CUT_ENDPOINT_PAIR_NOT_STORED}`;
  }

  if (fromLabel.length === 0) {
    return `${cutKindLabel} · ${SECURITY_EVIDENCE_PATH_CUT_SOURCE_ENDPOINT_NOT_STORED} → ${toLabel}`;
  }

  if (toLabel.length === 0) {
    return `${cutKindLabel} · ${fromLabel} → ${SECURITY_EVIDENCE_PATH_CUT_DESTINATION_ENDPOINT_NOT_STORED}`;
  }

  return `${cutKindLabel} · ${fromLabel} → ${toLabel}`;
}

const CUT_OPERATIONAL_COST_LABELS: Readonly<Record<string, string>> = {
  PublicAccessProperty: "a public access setting",
  PrivateEndpointDns: "private endpoint DNS",
  NetworkNsG: "a network security group",
  RoleAssignment: "a role assignment",
  IdentityFederation: "identity federation",
  Unknown: "not classified",
};

function resolveCutOperationalCostLabel(costClass: string): string | undefined {
  const trimmed = costClass.trim();

  if (trimmed.length === 0) {
    return undefined;
  }

  const direct = CUT_OPERATIONAL_COST_LABELS[trimmed];

  if (direct !== undefined) {
    return direct;
  }

  const lower = trimmed.toLowerCase();

  for (const key of Object.keys(CUT_OPERATIONAL_COST_LABELS)) {
    if (key.toLowerCase() === lower) {
      return CUT_OPERATIONAL_COST_LABELS[key];
    }
  }

  return undefined;
}

/** The explanation embeds the cost enum. Name that class in the sentence the operator reads. */
export function formatCutPointExplanationSummary(
  cutPoint: Pick<SecurityEvidencePathCutPoint, "explanationSummary" | "operationalCostClass">,
): string {
  const summary = cutPoint.explanationSummary;
  const costClass = cutPoint.operationalCostClass.trim();

  if (costClass.length === 0) {
    return summary;
  }

  return summary.replace(/operational cost\s+(\S+)/gi, (match, token) => {
    const label = resolveCutOperationalCostLabel(token);

    if (label === undefined) {
      return match;
    }

    return `operational cost ${label}`;
  });
}
