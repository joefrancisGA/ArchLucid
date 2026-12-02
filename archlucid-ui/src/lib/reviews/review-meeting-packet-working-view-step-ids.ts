/** Meeting-packet steps that deep-link into the review workspace (not programmatic exports). */
export const REVIEW_MEETING_PACKET_WORKING_VIEW_STEP_IDS = [
  "diagram",
  "findings",
  "sponsor-synopsis",
] as const;

export type ReviewMeetingPacketWorkingViewStepId =
  (typeof REVIEW_MEETING_PACKET_WORKING_VIEW_STEP_IDS)[number];

export function reviewMeetingPacketStepRequiresWorkingViewHonesty(stepId: string): boolean {
  return (REVIEW_MEETING_PACKET_WORKING_VIEW_STEP_IDS as readonly string[]).includes(stepId);
}
