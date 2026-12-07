"use client";

import { AssessmentCorrectionStatusPanel } from "@/components/governance/AssessmentCorrectionStatusPanel";
import {
  isAssessmentCorrectionDescriptorSha256,
  isAssessmentCorrectionGuid,
} from "@/lib/historical-revalidation/assessment-correction-status-api";

import { RunDetailAssessmentCorrectionStatusHonestyStrip } from "./RunDetailAssessmentCorrectionStatusHonestyStrip";

export type RunDetailAssessmentCorrectionStatusStripProps = {
  readonly manifestId: string | null;
  readonly assessmentId?: string | null;
  readonly descriptorSha256?: string | null;
};

function sealedAssessmentPinReady(assessmentId: string, descriptorSha256: string): boolean {
  return isAssessmentCorrectionGuid(assessmentId) && isAssessmentCorrectionDescriptorSha256(descriptorSha256);
}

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

  if (sealedAssessmentPinReady(trimmedAssessmentId, trimmedDescriptor)) {
    return (
      <div data-testid="run-detail-assessment-correction-panel">
        <AssessmentCorrectionStatusPanel
          initialOriginalAssessmentId={trimmedAssessmentId}
          initialOriginalDescriptorSha256={trimmedDescriptor}
          autoLoad
        />
      </div>
    );
  }

  return <RunDetailAssessmentCorrectionStatusHonestyStrip manifestId={manifestId} />;
}