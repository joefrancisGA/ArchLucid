import type { FeasibilityVerdictKind } from "@/types/feasibility-verdict";

export type VerdictTier = "Proceed" | "Remediate" | "Hold";

export const VERDICT_KIND_NOT_STORED_LABEL = "Verdict kind was not stored." as const;

export const VERDICT_NOT_STORED_LABEL = "Verdict was not stored." as const;

export const RISK_POSTURE_NOT_STORED_LABEL = "Risk posture was not stored." as const;

export function verdictTierFromFeasibilityKind(kind: FeasibilityVerdictKind): VerdictTier {
  switch (kind) {
    case "Feasible":
      return "Proceed";

    case "SoftInfeasible":
      return "Remediate";

    case "HardInfeasible":
      return "Hold";

    default:
      return "Remediate";
  }
}

export function verdictKindLabel(kind: FeasibilityVerdictKind | null | undefined): string {
  if (kind === null || kind === undefined) {
    return VERDICT_KIND_NOT_STORED_LABEL;
  }

  switch (kind) {
    case "Feasible":
    case "SoftInfeasible":
    case "HardInfeasible":
      return verdictTierFromFeasibilityKind(kind);
    default:
      return String(kind);
  }
}

export function verdictTierTone(tier: VerdictTier): "success" | "warning" | "danger" {
  switch (tier) {
    case "Proceed":
      return "success";

    case "Remediate":
      return "warning";

    case "Hold":
      return "danger";

    default:
      return "warning";
  }
}

export function verdictTierLabel(tier: VerdictTier): string {
  return tier;
}

/** Maps known postures conservatively. Unknown prose is not a stored verdict. */
export function tryVerdictTierFromRiskPosture(riskPosture: string | null | undefined): VerdictTier | null {
  const normalized = (riskPosture ?? "").trim().toLowerCase();
  if (/^(?:hold|blocked|critical|red|hard[ -]?infeasible)\.?$/.test(normalized)
    || /\b(?:critical hold|hold required)\b/.test(normalized)) {
    return "Hold";
  }
  if (/^(?:proceed|approved(?: with monitoring)?|low(?: risk)?|green|feasible)\.?$/.test(normalized)) {
    return "Proceed";
  }
  if (/^(?:remediate|elevated(?: residual risk)?|residual risk|medium|moderate|yellow|amber|soft[ -]?infeasible|approved with remediation items)\.?$/.test(normalized)) {
    return "Remediate";
  }
  return null;
}

export function verdictTierFromRiskPosture(riskPosture: string): VerdictTier {
  return tryVerdictTierFromRiskPosture(riskPosture) ?? "Remediate";
}
