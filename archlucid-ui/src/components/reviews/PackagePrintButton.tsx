"use client";

import { Button } from "@/components/ui/button";
import { SponsorExportSendHonestyStrip } from "@/components/exports/SponsorExportSendHonestyStrip";
import { RunDetailDeliverablesBlockedPrerequisiteLine } from "@/components/runs/RunDetailDeliverablesBlockedPrerequisiteLine";
import { WhyDisabledCtaHint } from "@/components/usability/WhyDisabledCtaHint";
import { PACKAGE_PRINT_EXPORT_FINALIZE_NOT_LOAD_FAILURE_LINE } from "@/lib/exports/package-print-export-finalize-not-load-failure-copy";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { PACKAGE_PRINT_BUTTON_LABEL, printPackagePage } from "@/lib/package-print-view";
import {
  runCollateralExportBlockedBecauseUnsealed,
  runCollateralSealedManifestCopyBlockedReason,
} from "@/lib/runs/run-collateral-sealed-manifest-guard";
import { cn } from "@/lib/utils";
import { whyDisabledPolicy } from "@/lib/why-disabled-cta";

type PackagePrintButtonProps = {
  readonly runId: string;
  readonly manifestVersion?: string | null;
};

/** Screen-only print CTA on the dedicated package print view (TB-2205). */
export function PackagePrintButton(props: PackagePrintButtonProps): React.ReactElement {
  const blockedReason = runCollateralSealedManifestCopyBlockedReason({
    runId: props.runId,
    manifestVersion: props.manifestVersion,
  });
  const hintId = "package-print-pdf-disabled-hint";

  if (blockedReason !== null) {
    return (
      <div className="inline-flex flex-col items-start gap-2">
        <Button
          type="button"
          variant="outline"
          size="sm"
          className="print:hidden"
          disabled
          data-testid="package-print-pdf-blocked"
        >
          {PACKAGE_PRINT_BUTTON_LABEL}
        </Button>
        <WhyDisabledCtaHint id={hintId} reason={whyDisabledPolicy(blockedReason)} testId={hintId} />
        {runCollateralExportBlockedBecauseUnsealed({
          runId: props.runId,
          manifestVersion: props.manifestVersion,
        }) ? (
          <RunDetailDeliverablesBlockedPrerequisiteLine packageSealed={false} testIdSuffix="package-print" />
        ) : null}
        <p
          className={cn("m-0 text-al-text-secondary print:hidden", OPERATOR_TYPOGRAPHY.helper)}
          data-testid="package-print-export-finalize-not-load-failure"
        >
          {PACKAGE_PRINT_EXPORT_FINALIZE_NOT_LOAD_FAILURE_LINE}
        </p>
        <SponsorExportSendHonestyStrip className="max-w-xl print:hidden" testIdPrefix="package-print-export" />
      </div>
    );
  }

  return (
    <div className="inline-flex flex-col items-start gap-2">
      <Button
        type="button"
        variant="outline"
        size="sm"
        className="print:hidden"
        data-testid="package-print-pdf"
        onClick={() => {
          printPackagePage();
        }}
      >
        {PACKAGE_PRINT_BUTTON_LABEL}
      </Button>
      <SponsorExportSendHonestyStrip className="max-w-xl print:hidden" testIdPrefix="package-print-export" />
    </div>
  );
}
