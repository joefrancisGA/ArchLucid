"use client";

import { AssessmentCorrectionStatusPanel } from "@/components/governance/AssessmentCorrectionStatusPanel";
import {
  RUN_DETAIL_ASSESSMENT_CORRECTION_STATUS_SECTION_ID,
  sealedAssessmentCorrectionPinReady,
} from "@/lib/historical-revalidation/assessment-correction-status-run-detail";

import { RunDetailAssessmentCorrectionStatusHonestyStrip } from "./RunDetailAssessmentCorrectionStatusHonestyStrip";
import { RunDetailAssessmentCorrectionStatusArtifactsAffordance } from "./RunDetailAssessmentCorrectionStatusArtifactsAffordance";

export type RunDetailAssessmentCorrectionStatusStripProps = {
  readonly manifestId: string | null;
  readonly assessmentId?: string | null;
  readonly descriptorSha256?: string | null;
  readonly runId?: string | null;
  readonly tabbedWorkspace?: boolean;
};

export function RunDetailAssessmentCorrectionStatusStrip(
  props: RunDetailAssessmentCorrectionStatusStripProps,
): React.JSX.Element | null {
  const manifestId = props.manifestId?.trim() ?? "";

  if (manifestId.length === 0) {
    return null;
  }

  const trimmedAssessmentId = typeof props.assessmentId === "string" ? props.assessmentId.trim() : "";
  const trimmedDescriptor =
    typeof props.descriptorSha256 === "string" ? props.descriptorSha256.trim().toLowerCase() : "";

  if (sealedAssessmentCorrectionPinReady(trimmedAssessmentId, trimmedDescriptor)) {
    return (
      <div
        id={RUN_DETAIL_ASSESSMENT_CORRECTION_STATUS_SECTION_ID}
        className="scroll-mt-24"
        data-testid="run-detail-assessment-correction-panel"
      >
        <AssessmentCorrectionStatusPanel
          initialOriginalAssessmentId={trimmedAssessmentId}
          initialOriginalDescriptorSha256={trimmedDescriptor}
          autoLoad
        />
        {props.tabbedWorkspace === true && typeof props.runId === "string" && props.runId.trim().length > 0 ? (
          <RunDetailAssessmentCorrectionStatusArtifactsAffordance
            runId={props.runId.trim()}
            assessmentId={trimmedAssessmentId}
            descriptorSha256={trimmedDescriptor}
            tabbedWorkspace
          />
        ) : null}
      </div>
    );
  }

  return (
    <div
      id={RUN_DETAIL_ASSESSMENT_CORRECTION_STATUS_SECTION_ID}
      className="scroll-mt-24"
      data-testid="run-detail-assessment-correction-honesty-wrap"
    >
      <RunDetailAssessmentCorrectionStatusHonestyStrip manifestId={manifestId} />
    </div>
  );
}