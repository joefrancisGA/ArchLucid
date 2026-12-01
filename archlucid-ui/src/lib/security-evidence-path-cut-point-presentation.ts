import {
  isSecurityEvidenceStoredFieldOmission,
  securityEvidencePathStoredText,
} from "@/lib/security-evidence-path-presentation";
import type { SecurityEvidencePathCutPoint } from "@/lib/security-evidence-path-types";
import { securityEvidencePathHopNodeName } from "@/lib/security-evidence-path-types";

export const SECURITY_EVIDENCE_PATH_CUT_KIND_NOT_STORED = "Cut kind was not stored." as const;

const CUT_POINT_SUMMARY_OMISSION = "Cut point summary was not stored." as const;

function isWithheldCutPointSummaryProse(value: string): boolean {
  const trimmed = value.trim();

  if (trimmed.length === 0) {
    return true;
  }

  if (isSecurityEvidenceStoredFieldOmission(trimmed)) {
    return true;
  }

  if (trimmed.endsWith(" was stored empty.") || trimmed.endsWith(" was stored empty")) {
    return true;
  }

  return false;
}

/** Reader-facing cut-point explanation summary, or null when the API stored omission or stored-empty honesty. */
export function formatSecurityEvidencePathCutPointExplanationSummaryDisplay(
  cutPoint: Pick<SecurityEvidencePathCutPoint, "explanationSummary" | "operationalCostClass">,
): string | null {
  const raw = cutPoint.explanationSummary.trim();

  if (raw.length === 0) {
    return null;
  }

  const normalized = securityEvidencePathStoredText(raw, CUT_POINT_SUMMARY_OMISSION);

  if (normalized === CUT_POINT_SUMMARY_OMISSION || isWithheldCutPointSummaryProse(normalized)) {
    return null;
  }

  const formatted = formatCutPointExplanationSummary(cutPoint).trim();

  if (formatted.length === 0 || isWithheldCutPointSummaryProse(formatted)) {
    return null;
  }

  return formatted;
}

export const SECURITY_EVIDENCE_PATH_CUT_ORDER_NOT_STORED = "Cut order was not stored." as const;

export function formatSecurityEvidencePathCutOrderDisplay(cutOrder: number | null | undefined): string {
  if (
    cutOrder === null
    || cutOrder === undefined
    || !Number.isFinite(cutOrder)
    || cutOrder < 0
  ) {
    return SECURITY_EVIDENCE_PATH_CUT_ORDER_NOT_STORED;
  }

  return String(cutOrder);
}

export function formatSecurityEvidencePathCutOrderPrefix(cutOrder: number | null | undefined): string {
  const display = formatSecurityEvidencePathCutOrderDisplay(cutOrder);

  if (display === SECURITY_EVIDENCE_PATH_CUT_ORDER_NOT_STORED) {
    return display;
  }

  return "#" + display;
}

export const SECURITY_EVIDENCE_PATH_CUT_ENDPOINT_PAIR_NOT_STORED =
  "Cut endpoints were not stored." as const;

export const SECURITY_EVIDENCE_PATH_CUT_SOURCE_ENDPOINT_NOT_STORED =
  "Source endpoint was not stored." as const;

export const SECURITY_EVIDENCE_PATH_CUT_DESTINATION_ENDPOINT_NOT_STORED =
  "Destination endpoint was not stored." as const;

export const SECURITY_EVIDENCE_PATH_CUT_SOURCE_ENDPOINT_STORED_EMPTY =
  "Source endpoint was stored empty." as const;

export const SECURITY_EVIDENCE_PATH_CUT_DESTINATION_ENDPOINT_STORED_EMPTY =
  "Destination endpoint was stored empty." as const;

const GENERIC_CUT_ENDPOINT_NOT_STORED = "Endpoint was not stored." as const;
const GENERIC_CUT_ENDPOINT_STORED_EMPTY = "Endpoint was stored empty." as const;

const HOP_CUT_SOURCE_ENDPOINT_NOT_STORED = "Hop source was not stored." as const;
const HOP_CUT_DESTINATION_ENDPOINT_NOT_STORED = "Hop destination was not stored." as const;
const HOP_CUT_SOURCE_ENDPOINT_STORED_EMPTY = "Hop source was stored empty." as const;
const HOP_CUT_DESTINATION_ENDPOINT_STORED_EMPTY = "Hop destination was stored empty." as const;

function formatSecurityEvidenceCutEndpointLabel(
  label: string | null | undefined,
  endpointNotStored: string,
  endpointStoredEmpty: string,
): string {
  const trimmed = label?.trim() ?? "";

  if (trimmed.length === 0) {
    return "";
  }

  const omissionNormalized = normalizeSecurityEvidenceCutEndpointHonesty(trimmed, endpointNotStored);

  if (omissionNormalized !== trimmed) {
    return omissionNormalized;
  }

  const storedEmptyNormalized = normalizeSecurityEvidenceCutEndpointHonesty(trimmed, endpointStoredEmpty);

  if (storedEmptyNormalized !== trimmed) {
    return storedEmptyNormalized;
  }

  const genericNotStored = normalizeSecurityEvidenceCutEndpointHonesty(
    trimmed,
    GENERIC_CUT_ENDPOINT_NOT_STORED,
  );

  if (genericNotStored !== trimmed) {
    return endpointNotStored;
  }

  const genericStoredEmpty = normalizeSecurityEvidenceCutEndpointHonesty(
    trimmed,
    GENERIC_CUT_ENDPOINT_STORED_EMPTY,
  );

  if (genericStoredEmpty !== trimmed) {
    return endpointStoredEmpty;
  }

  if (normalizeSecurityEvidenceCutEndpointHonesty(trimmed, HOP_CUT_SOURCE_ENDPOINT_NOT_STORED) === HOP_CUT_SOURCE_ENDPOINT_NOT_STORED) {
    return SECURITY_EVIDENCE_PATH_CUT_SOURCE_ENDPOINT_NOT_STORED;
  }

  if (normalizeSecurityEvidenceCutEndpointHonesty(trimmed, HOP_CUT_DESTINATION_ENDPOINT_NOT_STORED) === HOP_CUT_DESTINATION_ENDPOINT_NOT_STORED) {
    return SECURITY_EVIDENCE_PATH_CUT_DESTINATION_ENDPOINT_NOT_STORED;
  }

  if (normalizeSecurityEvidenceCutEndpointHonesty(trimmed, HOP_CUT_SOURCE_ENDPOINT_STORED_EMPTY) === HOP_CUT_SOURCE_ENDPOINT_STORED_EMPTY) {
    return SECURITY_EVIDENCE_PATH_CUT_SOURCE_ENDPOINT_STORED_EMPTY;
  }

  if (normalizeSecurityEvidenceCutEndpointHonesty(trimmed, HOP_CUT_DESTINATION_ENDPOINT_STORED_EMPTY) === HOP_CUT_DESTINATION_ENDPOINT_STORED_EMPTY) {
    return SECURITY_EVIDENCE_PATH_CUT_DESTINATION_ENDPOINT_STORED_EMPTY;
  }

    return securityEvidencePathHopNodeName(trimmed);
}

function normalizeSecurityEvidenceCutEndpointHonesty(label: string, canonical: string): string {
  const trimmed = label.trim();

  if (trimmed.length === 0) {
    return "";
  }

  const unpunctuated = canonical.endsWith(".") ? canonical.slice(0, -1) : canonical;

  if (trimmed === canonical || trimmed === unpunctuated) {
    return canonical;
  }

  return trimmed;
}

function normalizeSecurityEvidenceCutEndpointDisplay(label: string, notStored: string): string {
  return normalizeSecurityEvidenceCutEndpointHonesty(label, notStored);
}

/** Reader-facing `from → to` suffix for cut points and inspect lists. */
export function formatSecurityEvidencePathCutEndpointSuffix(
  fromNodeLabel: string | null | undefined,
  toNodeLabel: string | null | undefined,
): string {
  const fromLabel = formatSecurityEvidenceCutEndpointLabel(fromNodeLabel, SECURITY_EVIDENCE_PATH_CUT_SOURCE_ENDPOINT_NOT_STORED, SECURITY_EVIDENCE_PATH_CUT_SOURCE_ENDPOINT_STORED_EMPTY);
  const toLabel = formatSecurityEvidenceCutEndpointLabel(toNodeLabel, SECURITY_EVIDENCE_PATH_CUT_DESTINATION_ENDPOINT_NOT_STORED, SECURITY_EVIDENCE_PATH_CUT_DESTINATION_ENDPOINT_STORED_EMPTY);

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

/** Reader-facing destination endpoint on cut-point resource name / id rows. */
export function formatSecurityEvidenceCutPointToNodeResourceLabel(
  toNodeLabel: string | null | undefined,
): string {
  return formatSecurityEvidenceCutEndpointLabel(
    toNodeLabel,
    SECURITY_EVIDENCE_PATH_CUT_DESTINATION_ENDPOINT_NOT_STORED,
    SECURITY_EVIDENCE_PATH_CUT_DESTINATION_ENDPOINT_STORED_EMPTY,
  );
}

/** Short node name for resource name / id rows (node cuts persist the removed node on fromNodeId). */
export function formatSecurityEvidenceCutPointResourceNameLabel(
  cutPoint: Pick<SecurityEvidencePathCutPoint, "cutKind" | "fromNodeLabel" | "toNodeLabel">,
): string {
  const cutKindLabel = formatStoredCutKindLabel(cutPoint.cutKind);

  if (cutKindLabel === "Resource cut") {
    const fromLabel = formatSecurityEvidenceCutEndpointLabel(
      cutPoint.fromNodeLabel,
      SECURITY_EVIDENCE_PATH_CUT_SOURCE_ENDPOINT_NOT_STORED,
      SECURITY_EVIDENCE_PATH_CUT_SOURCE_ENDPOINT_STORED_EMPTY,
    );

    if (!shouldWithholdCutPointResourceNameLabel(fromLabel)) {
      return fromLabel;
    }

    const toFallback = formatSecurityEvidenceCutPointToNodeResourceLabel(cutPoint.toNodeLabel);

    return shouldWithholdCutPointResourceNameLabel(toFallback) ? "" : toFallback;
  }

  const toLabel = formatSecurityEvidenceCutPointToNodeResourceLabel(cutPoint.toNodeLabel);

  if (!shouldWithholdCutPointResourceNameLabel(toLabel)) {
    return toLabel;
  }

  const fromFallback = formatSecurityEvidenceCutEndpointLabel(
    cutPoint.fromNodeLabel,
    SECURITY_EVIDENCE_PATH_CUT_SOURCE_ENDPOINT_NOT_STORED,
    SECURITY_EVIDENCE_PATH_CUT_SOURCE_ENDPOINT_STORED_EMPTY,
  );

  return shouldWithholdCutPointResourceNameLabel(fromFallback) ? "" : fromFallback;
}

function shouldWithholdCutPointResourceNameLabel(label: string): boolean {
  return label.length === 0 || isSecurityEvidenceStoredFieldOmission(label);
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

    const enumCutPhrase = `${key} cut`;

    if (lower === enumCutPhrase.toLowerCase()) {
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
  const fromLabel = formatSecurityEvidenceCutEndpointLabel(cutPoint.fromNodeLabel, SECURITY_EVIDENCE_PATH_CUT_SOURCE_ENDPOINT_NOT_STORED, SECURITY_EVIDENCE_PATH_CUT_SOURCE_ENDPOINT_STORED_EMPTY);
  const toLabel = formatSecurityEvidenceCutEndpointLabel(cutPoint.toNodeLabel, SECURITY_EVIDENCE_PATH_CUT_DESTINATION_ENDPOINT_NOT_STORED, SECURITY_EVIDENCE_PATH_CUT_DESTINATION_ENDPOINT_STORED_EMPTY);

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

function escapeRegExp(value: string): string {
  return value.replace(/[.*+?^${}()|[\]\\]/g, "\\$&");
}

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

  for (const label of Object.values(CUT_OPERATIONAL_COST_LABELS)) {
    if (label.toLowerCase() === lower) {
      return label;
    }

    const withoutArticle = label.startsWith("a ") ? label.slice(2).trim() : label;

    if (withoutArticle.toLowerCase() === lower) {
      return label;
    }
  }

  return undefined;
}



const CUT_OPERATIONAL_COST_ENUM_SPACED_EXTRA: Readonly<Record<string, ReadonlyArray<string>>> = {
  NetworkNsG: ["Network NsG"],
};

function operationalCostEnumSpacedPhrases(enumKey: string): ReadonlyArray<string> {
  const phrases = [operationalCostEnumSpacedPhrase(enumKey)];
  const extra = CUT_OPERATIONAL_COST_ENUM_SPACED_EXTRA[enumKey];

  if (extra !== undefined) {
    for (const phrase of extra) {
      phrases.push(phrase);
    }
  }

  return phrases;
}
function operationalCostEnumSpacedPhrase(enumKey: string): string {
  return enumKey
    .replace(/([a-z])([A-Z])/g, "$1 $2")
    .replace(/([A-Z]+)([A-Z][a-z])/g, "$1 $2");
}
function cutOperationalCostReplacementPhrases(): ReadonlyArray<{ readonly phrase: string; readonly label: string }> {
  const entries: Array<{ phrase: string; label: string }> = [];

  for (const [key, label] of Object.entries(CUT_OPERATIONAL_COST_LABELS)) {
    entries.push({ phrase: key, label });

    for (const spacedPhrase of operationalCostEnumSpacedPhrases(key)) {
      entries.push({ phrase: spacedPhrase, label });
    }


    const withoutArticle = label.startsWith("a ") ? label.slice(2).trim() : label;

    entries.push({ phrase: withoutArticle, label });
    entries.push({ phrase: label, label });
  }

  return entries.sort((left, right) => right.phrase.length - left.phrase.length);
}


function humanizeEmbeddedGenericCutEndpointHonesty(summary: string): string {
  const replacements: ReadonlyArray<{ readonly pattern: RegExp; readonly replacement: string }> = [
    {
      pattern: /\bfrom Hop source was not stored\.?(?=\s|to\b)/gi,
      replacement: `from ${SECURITY_EVIDENCE_PATH_CUT_SOURCE_ENDPOINT_NOT_STORED}`,
    },
    {
      pattern: /\bto Hop destination was not stored\.?(?=\s|$)/gi,
      replacement: `to ${SECURITY_EVIDENCE_PATH_CUT_DESTINATION_ENDPOINT_NOT_STORED}`,
    },
    {
      pattern: /\bfrom Hop destination was not stored\.?(?=\s|to\b)/gi,
      replacement: `from ${SECURITY_EVIDENCE_PATH_CUT_DESTINATION_ENDPOINT_NOT_STORED}`,
    },
    {
      pattern: /\bto Hop source was not stored\.?(?=\s|$)/gi,
      replacement: `to ${SECURITY_EVIDENCE_PATH_CUT_SOURCE_ENDPOINT_NOT_STORED}`,
    },
        {
      pattern: /\bfrom Endpoint was not stored\.?(?=\s)/gi,
      replacement: `from ${SECURITY_EVIDENCE_PATH_CUT_SOURCE_ENDPOINT_NOT_STORED}`,
    },
    {
      pattern: /\bto Endpoint was not stored\.?(?=\s|$)/gi,
      replacement: `to ${SECURITY_EVIDENCE_PATH_CUT_DESTINATION_ENDPOINT_NOT_STORED}`,
    },
    {
      pattern: /\bnode Hop source was not stored\.?(?=\s)/gi,
      replacement: `node ${SECURITY_EVIDENCE_PATH_CUT_SOURCE_ENDPOINT_NOT_STORED}`,
    },
    {
      pattern: /\bnode Hop destination was not stored\.?(?=\s)/gi,
      replacement: `node ${SECURITY_EVIDENCE_PATH_CUT_DESTINATION_ENDPOINT_NOT_STORED}`,
    },
    {
      pattern: /\bnode Endpoint was not stored\.?(?=\s)/gi,
      replacement: `node ${SECURITY_EVIDENCE_PATH_CUT_SOURCE_ENDPOINT_NOT_STORED}`,
    },
    {
      pattern: /\bfrom Hop source was stored empty\.?(?=\s|to\b)/gi,
      replacement: `from ${SECURITY_EVIDENCE_PATH_CUT_SOURCE_ENDPOINT_STORED_EMPTY}`,
    },
    {
      pattern: /\bto Hop destination was stored empty\.?(?=\s|$)/gi,
      replacement: `to ${SECURITY_EVIDENCE_PATH_CUT_DESTINATION_ENDPOINT_STORED_EMPTY}`,
    },
    {
      pattern: /\bfrom Hop destination was stored empty\.?(?=\s|to\b)/gi,
      replacement: `from ${SECURITY_EVIDENCE_PATH_CUT_DESTINATION_ENDPOINT_STORED_EMPTY}`,
    },
    {
      pattern: /\bto Hop source was stored empty\.?(?=\s|$)/gi,
      replacement: `to ${SECURITY_EVIDENCE_PATH_CUT_SOURCE_ENDPOINT_STORED_EMPTY}`,
    },
        {
      pattern: /\bnode Hop source was stored empty\.?(?=\s)/gi,
      replacement: `node ${SECURITY_EVIDENCE_PATH_CUT_SOURCE_ENDPOINT_STORED_EMPTY}`,
    },
    {
      pattern: /\bnode Hop destination was stored empty\.?(?=\s)/gi,
      replacement: `node ${SECURITY_EVIDENCE_PATH_CUT_DESTINATION_ENDPOINT_STORED_EMPTY}`,
    },
    {
      pattern: /\bfrom Endpoint was stored empty\.?(?=\s)/gi,
      replacement: `from ${SECURITY_EVIDENCE_PATH_CUT_SOURCE_ENDPOINT_STORED_EMPTY}`,
    },
    {
      pattern: /\bto Endpoint was stored empty\.?(?=\s|$)/gi,
      replacement: `to ${SECURITY_EVIDENCE_PATH_CUT_DESTINATION_ENDPOINT_STORED_EMPTY}`,
    },
    {
      pattern: /\bnode Endpoint was stored empty\.?(?=\s)/gi,
      replacement: `node ${SECURITY_EVIDENCE_PATH_CUT_SOURCE_ENDPOINT_STORED_EMPTY}`,
    },
  ];

  let result = summary;

  for (const { pattern, replacement } of replacements) {
    result = result.replace(pattern, replacement);
  }

  return result;
}
/** The explanation embeds the cost enum. Name that class in the sentence the operator reads. */
export function formatCutPointExplanationSummary(
  cutPoint: Pick<SecurityEvidencePathCutPoint, "explanationSummary" | "operationalCostClass">,
): string {
  let summary = cutPoint.explanationSummary;

  for (const { phrase, label } of cutOperationalCostReplacementPhrases()) {
    const pattern = new RegExp("operational cost\\s+" + escapeRegExp(phrase) + "(?=\\s|[.,;)]|$)", "gi");

    summary = summary.replace(pattern, "operational cost " + label);
  }

  return humanizeEmbeddedGenericCutEndpointHonesty(summary);
}

