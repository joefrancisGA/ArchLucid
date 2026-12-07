"use client";

import Link from "next/link";

import { Button } from "@/components/ui/button";
import { StatusTag } from "@/components/ui/status-tag";
import { OPERATOR_LINK, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { cn } from "@/lib/utils";

export type RunDetailAssessmentCorrectionStatusHonestyStripProps = {
  readonly manifestId: string;
};

export function RunDetailAssessmentCorrectionStatusHonestyStrip(
  props: RunDetailAssessmentCorrectionStatusHonestyStripProps,
): React.JSX.Element {
  return (
    <section
      aria-labelledby="run-detail-assessment-correction-honesty-heading"
      className="space-y-2 rounded-md border border-al-border p-3 dark:border-neutral-700"
      data-testid="run-detail-assessment-correction-honesty"
    >
      <div className="flex flex-wrap items-center gap-2">
        <h2 id="run-detail-assessment-correction-honesty-heading" className={OPERATOR_TYPOGRAPHY.sectionTitle}>
          Assessment correction status
        </h2>
        <StatusTag kind="draft" label="Pin required" />
      </div>
      <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.body)}>
        This review has sealed record <code className="break-all">{props.manifestId}</code>, but correction status still
        needs the original assessment ID and original descriptor SHA-256 from the sealed assessment pin. ArchLucid does not
        derive those values on this page yet.
      </p>
      <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
        Next action: open sealed records, load correction status with the pinned assessment id and descriptor, or add the
        pin to the run detail API when the contract is available.
      </p>
      <div className="flex flex-wrap items-center gap-2">
        <Button type="button" variant="outline" size="sm" asChild>
          <Link href="/governance/sealed-records">Open sealed records</Link>
        </Button>
        <Link className={OPERATOR_LINK.inline} href="/governance/sealed-records">
          Load correction status manually
        </Link>
      </div>
    </section>
  );
}