"use client";

import { useProductLine } from "@/components/product-line/ProductLineProvider";
import { useLatestSnapshotCaptureIsPartial } from "@/hooks/use-latest-snapshot-capture-partial";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { isSecureNowProductLine } from "@/lib/product-line/securenow-cloud-platform-policy";
import {
  deliverablesBlockedPrerequisiteLine,
  resolveDeliverablesBlockedPrerequisiteKind,
} from "@/lib/runs/run-detail-deliverables-blocked-prerequisite-copy";
import { cn } from "@/lib/utils";

export type RunDetailDeliverablesBlockedPrerequisiteLineProps = {
  readonly packageSealed: boolean;
  /** Optional suffix appended to the `data-testid` to disambiguate multiple placements in tests. */
  readonly testIdSuffix?: string;
};

/** Names capture, seal, or finalize as the reason an export stays blocked. */
export function RunDetailDeliverablesBlockedPrerequisiteLine(
  props: RunDetailDeliverablesBlockedPrerequisiteLineProps,
): React.JSX.Element {
  const { productLine } = useProductLine();
  const captureIncomplete = useLatestSnapshotCaptureIsPartial(isSecureNowProductLine(productLine));
  const kind = resolveDeliverablesBlockedPrerequisiteKind({
    captureIncomplete,
    packageSealed: props.packageSealed,
  });

  return (
    <p
      className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
      data-testid={
        props.testIdSuffix
          ? `run-detail-deliverables-blocked-prerequisite-${props.testIdSuffix}`
          : "run-detail-deliverables-blocked-prerequisite"
      }
    >
      {deliverablesBlockedPrerequisiteLine(kind)}
    </p>
  );
}
