import type { FindingDispositionKind } from "@/lib/api/governance-stickiness-disposition-types";

export const CONDITIONAL_RISK_ACCEPTANCE_DISPOSITION_SUPPRESSION_MESSAGE =
  "Cannot record this disposition while conditional risk acceptance lifecycle suppresses the finding. "
  + "Record remediated or rejected as not applicable, or resolve the active waiver and reconsideration path first.";

export function isDispositionAllowedUnderConditionalSuppression(kind: FindingDispositionKind): boolean {
  return kind === "Remediated" || kind === "RejectedAsNotApplicable";
}

export function conditionalSuppressionDispositionBlockedReason(
  findingSuppressed: boolean,
  disposition: FindingDispositionKind,
): string | null {
  if (!findingSuppressed)
    return null;

  if (isDispositionAllowedUnderConditionalSuppression(disposition))
    return null;

  return CONDITIONAL_RISK_ACCEPTANCE_DISPOSITION_SUPPRESSION_MESSAGE;
}