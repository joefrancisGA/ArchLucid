const REVIEW_PROPERTY = "evidenceContradiction.review.v1";
const ASSOCIATED_RULE = "unresolved-evidence-contradiction";
export const CONTRADICTION_STATUS = "Unresolved evidence conflict";
export const CONTRADICTION_LIMIT = "Neither exposure nor absence of exposure is established.";

type Observation = {
  readonly value: string;
  readonly source: string;
  readonly evidenceReference: string;
  readonly provenance: string;
};

export type EvidenceContradictionReview = {
  readonly observations: readonly Observation[];
  readonly nextStep: string;
};

export function isScopedContradiction(record: Record<string, unknown>): boolean {
  return record.findingType === "EvidenceContradiction" && record.policyRuleId === ASSOCIATED_RULE;
}

function isReference(value: unknown): value is string {
  return typeof value === "string" && value.length > 0 && value.length <= 256
    && /^[a-z0-9._:/-]+$/iu.test(value) && !value.includes("://");
}

function isObservation(value: unknown): value is Observation {
  if (typeof value !== "object" || value === null) return false;
  const row = value as Record<string, unknown>;
  return typeof row.value === "string" && row.value.length <= 64
    && /^(?:true|false|secured-by-perimeter|[0-9.]*[0-9][0-9.]*)$/u.test(row.value)
    && isReference(row.source) && isReference(row.evidenceReference) && isReference(row.provenance);
}

export function readEvidenceContradictionReview(record: Record<string, unknown>): EvidenceContradictionReview | null {
  if (!isScopedContradiction(record) || record.properties === null || typeof record.properties !== "object") return null;
  const raw = (record.properties as Record<string, unknown>)[REVIEW_PROPERTY];
  if (typeof raw !== "string" || raw.length > 21_000) return null;

  try {
    const row: unknown = JSON.parse(raw);
    if (typeof row !== "object" || row === null) return null;
    const candidate = row as Record<string, unknown>;
    const observations = candidate.observations;
    const nextStep = candidate.nextStep;
    if (candidate.schemaVersion !== 1 || !Array.isArray(observations)
      || observations.length < 2 || observations.length > 32 || !observations.every(isObservation)
      || new Set(observations.map((item) => item.value)).size < 2
      || typeof nextStep !== "string" || nextStep.trim().length === 0 || nextStep.length > 300
      || /[\u0000-\u001f\u007f-\u009f]/u.test(nextStep)) return null;
    return { observations, nextStep };
  } catch {
    return null;
  }
}

export function formatEvidenceContradictionReview(review: EvidenceContradictionReview): string {
  return [
    CONTRADICTION_STATUS, CONTRADICTION_LIMIT, "",
    ...review.observations.map((row) =>
      `Recorded as ${row.value} | Source ${row.source} | Evidence reference ${row.evidenceReference} | Provenance ${row.provenance}`),
    "", review.nextStep, "A reviewer decision is human judgment, not deterministic proof.", "",
  ].join("\n");
}
