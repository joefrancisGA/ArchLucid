"use client";

import { WorkingArchitectureNestedKeyboardHint } from "@/components/architecture/WorkingArchitectureNestedKeyboardHint";
import { WorkingArchitectureNestedToolContextStrip } from "@/components/architecture/WorkingArchitectureNestedToolContextStrip";
import { WorkingArchitectureNestedWayfinding } from "@/components/architecture/WorkingArchitectureNestedWayfinding";
import { WorkingNestedArchitectureIdentityChromeMount } from "@/components/architecture/WorkingNestedArchitectureIdentityChromeMount";
import { PageHeaderClaimDiscipline } from "@/components/operator/page-header-claim-discipline";
import { WorkingUnlinkedReviewHonestyBanner } from "@/components/reviews/WorkingUnlinkedReviewHonestyBanner";
import {
  workingArchitectureNestedClaimDiscipline,
  workingArchitectureNestedClaimDisciplineTestId,
} from "@/lib/architecture/working-architecture-nested-tool-copy";

export type RunDetailWorkingArchitectureIdentityChromeProps = {
  readonly parentArchitectureId: string | null;
};

/**
 * Working-architecture nested identity + honesty chrome for review detail.
 * Bundled as one deferred client leaf so First Load JS does not pay for each strip.
 */
export function RunDetailWorkingArchitectureIdentityChrome(
  props: RunDetailWorkingArchitectureIdentityChromeProps,
): React.JSX.Element {
  const parentArchitectureId = props.parentArchitectureId?.trim() ?? "";

  return (
    <>
      <WorkingNestedArchitectureIdentityChromeMount
        parentArchitectureId={props.parentArchitectureId}
      />
      {parentArchitectureId.length > 0 ? (
        <>
          <WorkingArchitectureNestedWayfinding architectureId={parentArchitectureId} toolLabel="Review" />
          <WorkingArchitectureNestedToolContextStrip toolLabel="Review" />
          <PageHeaderClaimDiscipline
            text={workingArchitectureNestedClaimDiscipline("Review")}
            testId={workingArchitectureNestedClaimDisciplineTestId("Review")}
          />
          <WorkingArchitectureNestedKeyboardHint toolLabel="Review" />
        </>
      ) : null}

      <WorkingUnlinkedReviewHonestyBanner architectureId={props.parentArchitectureId} />
    </>
  );
}
