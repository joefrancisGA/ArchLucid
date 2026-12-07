"use client";

import { AssessmentCorrectionStatusPanel } from "@/components/governance/AssessmentCorrectionStatusPanel";
import {
  resolveRunDetailAssessmentCorrectionPin,
  sealedAssessmentCorrectionPinReady,
} from "@/lib/historical-revalidation/assessment-correction-status-run-detail";

export function ManifestDetailAssessmentCorrectionPanel(props: {
  readonly runId: string;
  readonly manifestHash: string;
}) {
  const pin = resolveRunDetailAssessmentCorrectionPin({
    routeRunId: props.runId,
    manifestHashForUi: props.manifestHash,
  });

  if (!sealedAssessmentCorrectionPinReady(pin.assessmentId, pin.descriptorSha256)) {
    return null;
  }

  return (
    <AssessmentCorrectionStatusPanel
      initialOriginalAssessmentId={pin.assessmentId}
      initialOriginalDescriptorSha256={pin.descriptorSha256}
      autoLoad
    />
  );
}