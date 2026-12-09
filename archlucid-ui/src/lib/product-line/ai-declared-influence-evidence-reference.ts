/** Matches `ArchLucid.Core.InfraEvidence.AiDeclaredInfluenceEvidenceReference`. */
export const AI_DECLARED_INFLUENCE_EVIDENCE_PREFIX = "ai-influence:v1";

export function formatAiDeclaredInfluenceEvidenceReference(sourceLabel: string): string {
  const trimmed = sourceLabel.trim();

  if (trimmed.length === 0) {
    throw new Error("Source label is required.");
  }

  return `${AI_DECLARED_INFLUENCE_EVIDENCE_PREFIX}|sourceLabel=${trimmed}`;
}

export function tryParseAiDeclaredInfluenceEvidenceReference(
  evidenceReference: string | null | undefined,
): string | null {
  if (evidenceReference == null) {
    return null;
  }

  const trimmed = evidenceReference.trim();

  if (!trimmed.toLowerCase().startsWith(AI_DECLARED_INFLUENCE_EVIDENCE_PREFIX)) {
    return null;
  }

  const sourceIndex = trimmed.toLowerCase().indexOf("sourcelabel=");

  if (sourceIndex < 0) {
    return null;
  }

  const label = trimmed.slice(sourceIndex + "sourcelabel=".length).trim();

  return label.length > 0 ? label : null;
}