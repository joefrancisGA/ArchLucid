"use client";

import Link from "next/link";

import { Button } from "@/components/ui/button";
import { OPERATOR_LINK, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import {
  requestAssessmentCorrectionStatusDownloadInPage,
  runDetailAssessmentCorrectionStatusExportHref,
  runDetailAssessmentCorrectionStatusSectionHref,
  sealedAssessmentCorrectionPinReady,
} from "@/lib/historical-revalidation/assessment-correction-status-run-detail";
import { cn } from "@/lib/utils";

export type RunDetailAssessmentCorrectionStatusArtifactsAffordanceProps = {
  readonly runId: string;
  readonly assessmentId: string | null | undefined;
  readonly descriptorSha256: string | null | undefined;
  readonly tabbedWorkspace: boolean;
};

export function RunDetailAssessmentCorrectionStatusArtifactsAffordance(
  props: RunDetailAssessmentCorrectionStatusArtifactsAffordanceProps,
): React.JSX.Element | null {
  if (!sealedAssessmentCorrectionPinReady(props.assessmentId, props.descriptorSha256)) {
    return null;
  }

  const sectionHref = runDetailAssessmentCorrectionStatusSectionHref(props.runId, {
    tabbedWorkspace: props.tabbedWorkspace,
  });
  const exportHref = runDetailAssessmentCorrectionStatusExportHref(props.runId, {
    tabbedWorkspace: props.tabbedWorkspace,
  });

  return (
    <div
      className="flex max-w-[18rem] flex-col gap-1"
      data-testid="run-detail-assessment-correction-export-affordance"
    >
      {props.tabbedWorkspace ? (
        <Button type="button" variant="outline" size="sm" asChild>
          <Link
            href={exportHref}
            data-testid="run-detail-assessment-correction-export-link"
          >
            Download assessment correction status
          </Link>
        </Button>
      ) : (
        <Button
          type="button"
          variant="outline"
          size="sm"
          data-testid="run-detail-assessment-correction-export-trigger"
          onClick={() => {
            requestAssessmentCorrectionStatusDownloadInPage();
            document.getElementById(sectionHref.replace(/^#/, ""))?.scrollIntoView({
              behavior: "smooth",
              block: "start",
            });
          }}
        >
          Download assessment correction status
        </Button>
      )}
      <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
        Plain-text original versus corrected disposition.{" "}
        <Link href={sectionHref} className={OPERATOR_LINK.inline}>
          Open correction status
        </Link>
        {props.tabbedWorkspace ? " on Activity." : "."}
      </p>
    </div>
  );
}