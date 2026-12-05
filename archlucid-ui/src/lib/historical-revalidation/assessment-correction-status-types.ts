export type AssessmentCorrectionDisplayState =
  | "originalSealed"
  | "investigationPending"
  | "authoritativeCorrected"
  | "confirmedInvalid"
  | "ambiguous"
  | "unverified";

export type AssessmentCorrectionInvestigationState =
  | "originalSealed"
  | "investigationPending"
  | "confirmedInvalidity"
  | "approvedSuccessor";

export type AssessmentCorrectionSupersessionRow = {
  readonly supersessionId: string;
  readonly originalAssessmentId: string;
  readonly correctedAssessmentId: string;
  readonly originalDescriptorSha256: string;
  readonly correctedOutputSha256: string;
  readonly actorPrincipalId: string;
  readonly investigationState: AssessmentCorrectionInvestigationState;
  readonly recordedAtUtc: string;
  readonly campaignId: string | null;
  readonly supersessionApprovalId: string | null;
};

export type AssessmentCorrectionStatusView = {
  readonly originalAssessmentId: string;
  readonly authoritativeAssessmentId: string | null;
  readonly state: AssessmentCorrectionDisplayState;
  readonly history: readonly AssessmentCorrectionSupersessionRow[];
};