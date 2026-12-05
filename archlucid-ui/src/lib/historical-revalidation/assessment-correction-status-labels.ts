import type { AssessmentCorrectionDisplayState } from "./assessment-correction-status-types";

export function assessmentCorrectionDisplayStateLabel(state: AssessmentCorrectionDisplayState): string {
  switch (state) {
    case "originalSealed":
      return "Original sealed assessment remains authoritative";
    case "investigationPending":
      return "Investigation pending — successor not yet authoritative";
    case "authoritativeCorrected":
      return "Authoritative corrected assessment available";
    case "confirmedInvalid":
      return "Confirmed invalid — original not authoritative";
    case "ambiguous":
      return "Ambiguous supersession history";
    case "unverified":
      return "Unverified — incomplete coverage or descriptor pin";
    default: {
      const exhaustive: never = state;

      return exhaustive;
    }
  }
}