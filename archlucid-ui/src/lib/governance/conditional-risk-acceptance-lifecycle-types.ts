export type ConditionalRiskAcceptanceLifecycleWireOutcome =
  | "Covered"
  | "ReviewRequired"
  | "EvidenceInsufficient"
  | "Expired"
  | "LegacyUnverified"
  | "Unauthorized"
  | "OutOfScope";

export type ConditionalRiskAcceptanceNoticeObligationState = "None" | "IntentRecorded" | "Unresolved";

export type ConditionalRiskAcceptanceLifecycleEpisodeView = {
  readonly episodeId: string;
  readonly openedAtUtc: string;
  readonly closedAtUtc: string | null;
  readonly escalatedAtUtc: string | null;
  readonly noticeObligation: ConditionalRiskAcceptanceNoticeObligationState;
};

export type ConditionalRiskAcceptanceLifecycleView = {
  readonly riskExceptionId: string;
  readonly findingId: string;
  readonly outcome: ConditionalRiskAcceptanceLifecycleWireOutcome | null;
  readonly findingSuppressed: boolean;
  readonly evaluatedAtUtc: string | null;
  readonly approvalRevision: number | null;
  readonly episodes: readonly ConditionalRiskAcceptanceLifecycleEpisodeView[];
};