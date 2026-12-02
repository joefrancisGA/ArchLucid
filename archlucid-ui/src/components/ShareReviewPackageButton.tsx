"use client";

import { useCallback, useState } from "react";

import { Button } from "@/components/ui/button";
import { RunDetailDeliverablesBlockedPrerequisiteLine } from "@/components/runs/RunDetailDeliverablesBlockedPrerequisiteLine";
import { WhyDisabledCtaHint } from "@/components/usability/WhyDisabledCtaHint";
import { getFirstValueReportMarkdown } from "@/lib/api";
import { triggerBrowserBlobDownload } from "@/lib/api/downloads-blob-trigger-browser";
import { toApiLoadFailure } from "@/lib/api-load-failure";
import { firstValueReportMutationBlockedReason } from "@/lib/pilots/first-value-report-mutation-blocked-reason";
import {
  runCollateralExportBlockedBecauseUnsealed,
  runCollateralSealedManifestCopyBlockedReason,
} from "@/lib/runs/run-collateral-sealed-manifest-guard";
import { SHARE_REVIEW_PACKAGE_UNSEALED_NOT_LOAD_FAILURE_LINE } from "@/lib/reviews/share-review-package-unsealed-not-load-failure-copy";
import { whyDisabledNeedsPrerequisite, whyDisabledPolicy } from "@/lib/why-disabled-cta";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { REVIEW_SHARE_PACKAGE_COMMIT_DISABLED_LINE } from "@/lib/reviews/review-commit-evidence-before-seal-copy";
import { SHARE_REVIEW_PACKAGE_POST_SEAL_API_FAILURE_LINE } from "@/lib/reviews/share-review-package-post-seal-api-failure-copy";
import { showError, showMutationError, showSuccess } from "@/lib/toast";
import { cn } from "@/lib/utils";

export type ShareReviewPackageButtonProps = {
  readonly runId: string;
  readonly systemName: string;
  readonly committed: boolean;
  readonly manifestVersion?: string | null;
  readonly variant?: "default" | "outline" | "secondary";
  readonly size?: "default" | "sm";
};

/** Downloads the sponsor first-value Markdown report in one click. */
export function ShareReviewPackageButton(props: ShareReviewPackageButtonProps): React.JSX.Element {
  const { runId, systemName, committed, manifestVersion, variant = "outline", size = "sm" } = props;
  const [busy, setBusy] = useState(false);
  const [sharePostSealApiFailure, setSharePostSealApiFailure] = useState(false);
  const sealedManifestBlockedReason = runCollateralSealedManifestCopyBlockedReason({
    runId,
    manifestVersion,
  });
  const shareDisabledReason = sealedManifestBlockedReason !== null
    ? whyDisabledPolicy(sealedManifestBlockedReason)
    : (committed ? null : whyDisabledNeedsPrerequisite("a finalized review"));
  const shareDisabledHintId = "share-review-package-disabled-hint";
  const shareReviewPackageUnsealed = runCollateralExportBlockedBecauseUnsealed({ runId, manifestVersion });

  const onShare = useCallback(async () => {
    setBusy(true);
    setSharePostSealApiFailure(false);

    try {
      const markdown = await getFirstValueReportMarkdown(runId);

      if (markdown === null || markdown.trim().length === 0) {
        showError("Share review", "Finalize the review before generating the sponsor report.");

        return;
      }

      const blob = new Blob([markdown], { type: "text/markdown;charset=utf-8" });
      const slug = systemName.toLowerCase().replace(/[^a-z0-9]+/g, "-").replace(/^-|-$/g, "");

      await triggerBrowserBlobDownload(blob, `sponsor-${slug || runId}.md`);
      showSuccess("Sponsor report ready — download started.");
    } catch (error: unknown) {
      const failure = toApiLoadFailure(error);
      const blocked = firstValueReportMutationBlockedReason(failure);
      setSharePostSealApiFailure(committed && blocked === null);

      showMutationError("Share review", blocked ?? failure.message);
    } finally {
      setBusy(false);
    }
  }, [runId, systemName, committed]);

  return (
    <div className="inline-flex flex-col items-start gap-1">
      <Button
        type="button"
        variant={variant}
        size={size}
        disabled={shareDisabledReason !== null || busy}
        aria-describedby={shareDisabledReason === null ? undefined : shareDisabledHintId}
        data-testid="share-review-package-button"
        onClick={() => void onShare()}
      >
        {busy ? "Preparing…" : "Share review"}
      </Button>
      <WhyDisabledCtaHint
        id={shareDisabledHintId}
        reason={shareDisabledReason}
        testId={shareDisabledHintId}
      />
      {shareDisabledReason !== null && shareReviewPackageUnsealed ? (
        <>
          <RunDetailDeliverablesBlockedPrerequisiteLine packageSealed={false} testIdSuffix="share-review-package" />
          <p
            className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
            data-testid="share-review-package-unsealed-not-load-failure"
          >
            {SHARE_REVIEW_PACKAGE_UNSEALED_NOT_LOAD_FAILURE_LINE}
          </p>
        </>
      ) : null}
      {shareDisabledReason !== null && !committed && !shareReviewPackageUnsealed ? (
        <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)} data-testid="share-review-package-commit-disabled-line">
          {REVIEW_SHARE_PACKAGE_COMMIT_DISABLED_LINE}
        </p>
      ) : null}
      {sharePostSealApiFailure ? (
        <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)} data-testid="share-review-package-post-seal-api-failure">
          {SHARE_REVIEW_PACKAGE_POST_SEAL_API_FAILURE_LINE}
        </p>
      ) : null}
    </div>
  );
}
