import { resolveFindingProvenance } from "@/lib/findings/finding-provenance-display";
import type { QuickDecisionFinding } from "@/lib/quick-decision-summary-derive";
import { hasFindingSeverityAtLeast } from "@/lib/quick-decision-severity-labels";

function combinedFindingText(finding: QuickDecisionFinding): string {
  return `${finding.title}\n${finding.recommendation}\n${finding.aiReasoning.reasoningTrace}`;
}

function textIncludesAny(text: string, needles: readonly string[]): boolean {
  const lower = text.toLowerCase();

  for (const needle of needles) {
    if (lower.includes(needle)) {
      return true;
    }
  }

  return false;
}

function provenanceForFinding(finding: QuickDecisionFinding) {
  return resolveFindingProvenance({
    trustLabel: finding.trustLabel,
    policyRuleId: finding.policyRuleId,
    evidenceRefCount: finding.evidenceRefCount,
    confidenceLevel: finding.confidenceLevel,
  });
}

function readArchitectureIntelligenceWireProperty(
  finding: QuickDecisionFinding,
  propertyKey: string,
  trim = true,
): string | null {
  try {
    const parsed: unknown = JSON.parse(finding.aiReasoning.wireJson);

    if (parsed === null || typeof parsed !== "object" || Array.isArray(parsed)) {
      return null;
    }

    const record = parsed as {
      properties?: Record<string, unknown>;
      Properties?: Record<string, unknown>;
    };
    const properties = record.properties ?? record.Properties;

    if (properties === null || properties === undefined || typeof properties !== "object") {
      return null;
    }

    const value = properties[propertyKey];

    return typeof value === "string" && value.trim().length > 0 ? (trim ? value.trim() : value) : null;
  } catch {
    return null;
  }
}

export function isAdversarialHypothesisLaneFinding(finding: QuickDecisionFinding): boolean {
  if (finding.isMuted) {
    return false;
  }

  const adversarialLane = readArchitectureIntelligenceWireProperty(
    finding,
    "architectureIntelligence.adversarialLane",
  );

  if (adversarialLane === "AdversarialChallenge") {
    return true;
  }

  const presentation = readArchitectureIntelligenceWireProperty(
    finding,
    "architectureIntelligence.provenancePresentation",
  );

  return presentation === "Hypothesis";
}

/** Match the server's typed conflict rows without inferring resolution from ordinary dispositions or muting. */
export function isUnresolvedAuthorityConflictFinding(finding: QuickDecisionFinding): boolean {
  const kind = readFindingWireStringProperty(finding, "findingType", false);
  if (kind === "FindingMergeConflict") {
    return true;
  }

  if (kind === "FindingMergeConflictResolved") {
    const action = readArchitectureIntelligenceWireProperty(finding, "findingMerge.resolutionAction", false);
    return action !== "AcceptPrimary" && action !== "AcceptAlternate";
  }

  return kind === "EvidenceContradiction" && finding.policyRuleId === "unresolved-evidence-contradiction";
}

/** ADR 0063 merge conflicts surface as triage rows, not hidden engine failures. */
export function isFindingMergeConflictReviewFinding(finding: QuickDecisionFinding): boolean {
  if (finding.isMuted) {
    return false;
  }

  const resolution = readArchitectureIntelligenceWireProperty(finding, "findingMerge.resolutionAction");
  if (resolution === "AcceptPrimary" || resolution === "AcceptAlternate") {
    return false;
  }

  if ((finding.policyRuleId ?? "").trim() === "finding-merge-conflict") {
    return true;
  }

  const conflictFlag = readArchitectureIntelligenceWireProperty(finding, "findingMerge.conflict");

  return conflictFlag === "True";
}

/** TB-2302: blocked checks and missing facts surface as questions, not confirmed Critical defects. */
export function isCannotDetermineReviewFinding(finding: QuickDecisionFinding): boolean {
  if (finding.isMuted || isAdversarialHypothesisLaneFinding(finding)) {
    return false;
  }

  const text = combinedFindingText(finding);

  if (
    textIncludesAny(text, [
      "cannot determine",
      "cannot verify",
      "insufficient evidence",
      "unable to verify",
      "cannot validate",
      "cannot confirm",
    ])
  ) {
    return true;
  }

  const provenance = provenanceForFinding(finding);

  if (provenance.grounding !== "Ungrounded" || !hasFindingSeverityAtLeast(finding.severityValue, 2)) {
    return false;
  }

  return textIncludesAny(text, ["missing", "not found", "unknown", "not documented", "absent"]);
}

/** TB-2315: exploratory adversarial lane — verify before treating as publishable fact. */
export function isVerifyHypothesisReviewFinding(finding: QuickDecisionFinding): boolean {
  if (finding.isMuted) {
    return false;
  }

  if (isAdversarialHypothesisLaneFinding(finding)) {
    return true;
  }

  const provenance = provenanceForFinding(finding);
  const label = (finding.trustLabel ?? "").trim();

  if (
    provenance.grounding === "Ungrounded"
    && (provenance.origin === "Heuristic"
      || provenance.origin === "MissingCitation"
      || (provenance.origin === "AI-generated" && (label === "Heuristic" || label === "MissingCitation")))
  ) {
    return true;
  }

  return textIncludesAny(combinedFindingText(finding), [
    "hypothesis",
    "exploratory challenge",
    "speculative",
    "adversarial challenge",
    "falsify/confirm with",
  ]);
}

/** TB-2310: diagram vs narrative and opposite conclusions on shared evidence. */
export function isContradictionReviewFinding(finding: QuickDecisionFinding): boolean {
  if (finding.isMuted) {
    return false;
  }

  const rule = (finding.policyRuleId ?? "").trim().toLowerCase();
  const text = combinedFindingText(finding);

  if (rule.includes("contradict")) {
    return true;
  }

  return textIncludesAny(text, ["contradict", "conflicts with", "opposite conclusion", "diagram vs"]);
}

function readFindingWireStringProperty(
  finding: QuickDecisionFinding,
  propertyKey: string,
  trim = true,
): string | null {
  try {
    const parsed: unknown = JSON.parse(finding.aiReasoning.wireJson);

    if (parsed === null || typeof parsed !== "object" || Array.isArray(parsed)) {
      return null;
    }

    const record = parsed as Record<string, unknown>;
    const value = record[propertyKey] ?? record[propertyKey.charAt(0).toUpperCase() + propertyKey.slice(1)];

    return typeof value === "string" && value.trim().length > 0 ? (trim ? value.trim() : value) : null;
  } catch {
    return null;
  }
}

/** TB-2346: required-capability-coverage engine rows block finalize when quality gate is enabled. */
export function isRequiredCapabilityCoverageReviewFinding(finding: QuickDecisionFinding): boolean {
  if (finding.isMuted) {
    return false;
  }

  const engineType = readFindingWireStringProperty(finding, "engineType");

  if (engineType?.toLowerCase() === "required-capability-coverage") {
    return true;
  }

  const findingType = readFindingWireStringProperty(finding, "findingType");

  return findingType === "RequiredCapabilityCoverageFinding";
}

/** TB-2308 / TB-2313 / TB-2314: requirement, failure-mode, and data-class coverage gaps. */
export function isCoverageGapReviewFinding(finding: QuickDecisionFinding): boolean {
  if (finding.isMuted) {
    return false;
  }

  const rule = (finding.policyRuleId ?? "").trim().toLowerCase();
  const text = combinedFindingText(finding);

  if (rule.includes("requirement-coverage") || rule.includes("requirement_coverage")) {
    return true;
  }

  if (textIncludesAny(text, ["uncovered requirement", "no design decision", "requirement lacks"])) {
    return true;
  }

  if (textIncludesAny(text, ["failure mode"]) && textIncludesAny(text, ["missing", "not documented", "unknown"])) {
    return true;
  }

  if (textIncludesAny(text, ["data classification", "data class"]) && textIncludesAny(text, ["unknown", "missing"])) {
    return true;
  }

  return false;
}
