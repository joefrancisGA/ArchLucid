"use client";
import { cn } from "@/lib/utils";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";

import { useState, type ReactElement } from "react";

import { Button } from "@/components/ui/button";
import { RunDetailDeliverablesBlockedPrerequisiteLine } from "@/components/runs/RunDetailDeliverablesBlockedPrerequisiteLine";
import { BUYER_DOWNLOAD_REVIEW_RECORD_JSON } from "@/lib/buyer/buyer-polish-copy";
import { useProductionDeskChrome } from "@/hooks/useProductionDeskChrome";
import type { CareerArtifactHonestyInput } from "@/lib/career-artifact/career-artifact-honesty";
import { fetchManifestJsonText, manifestJsonDownloadFileName } from "@/lib/manifest-json-fetch";
import { signedReviewRecordBlockedReason } from "@/lib/manifest/signed-review-record-blocked-reason";
import { toApiLoadFailure } from "@/lib/api-load-failure";
import { buildSealedManifestExportJson } from "@/lib/sealed-manifest-json-export";

import { MANIFEST_JSON_ACTIONS_UNSEALED_NOT_LOAD_FAILURE_LINE } from "@/lib/exports/manifest-json-actions-unsealed-not-load-failure-copy";
import {
  runCollateralExportBlockedBecauseUnsealed,
  runCollateralSealedManifestCopyBlockedReason,
} from "@/lib/runs/run-collateral-sealed-manifest-guard";

type DownloadManifestButtonProps = {
  readonly runId: string;
  readonly manifestVersion?: string | null;
  readonly className?: string;
  readonly buyerPolishedLayout?: boolean;
  readonly careerArtifactHonesty?: Omit<CareerArtifactHonestyInput, "artifactKind" | "runId" | "workingDesk">;
};

/** One-click browser download of the committed finalized review record JSON for a review. */
export function DownloadManifestButton(props: DownloadManifestButtonProps): ReactElement {
  const { runId, manifestVersion, className, buyerPolishedLayout, careerArtifactHonesty } = props;
  const workingDesk = useProductionDeskChrome();
  const [downloading, setDownloading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const sealedManifestBlockedReason = runCollateralSealedManifestCopyBlockedReason({
    runId,
    manifestVersion,
  });
  const manifestJsonUnsealed = runCollateralExportBlockedBecauseUnsealed({ runId, manifestVersion });

  const onDownload = async (): Promise<void> => {
    if (sealedManifestBlockedReason !== null) {
      setError(sealedManifestBlockedReason);
      return;
    }

    setDownloading(true);
    setError(null);

    try {
      const jsonText = await fetchManifestJsonText(runId);
      const exportResult = buildSealedManifestExportJson({
        rawManifestJson: jsonText,
        runId,
        workingDesk,
        careerArtifactHonesty,
      });

      if (!exportResult.ok) {
        setError(exportResult.blockedReason);
        return;
      }

      const blob = new Blob([exportResult.jsonText], { type: "application/json" });
      const objectUrl = URL.createObjectURL(blob);
      const anchor = document.createElement("a");
      anchor.href = objectUrl;
      anchor.download = manifestJsonDownloadFileName(runId);
      anchor.click();
      URL.revokeObjectURL(objectUrl);
    } catch (downloadError) {
      const failure = toApiLoadFailure(downloadError);
      const blockedReason = signedReviewRecordBlockedReason(failure);
      const message =
        blockedReason ??
        (downloadError instanceof Error
          ? downloadError.message
          : "Could not download review record JSON — check connectivity and try again.");
      setError(message);
    } finally {
      setDownloading(false);
    }
  };

  return (
    <div className={className ?? "space-y-2"}>
      <Button
        type="button"
        variant="outline"
        size="sm"
        data-testid="download-manifest-json-button"
        disabled={downloading || sealedManifestBlockedReason !== null}
        className="border-neutral-300 dark:border-neutral-600"
        onClick={() => void onDownload()}
      >
        {downloading ? "Preparing JSON…" : buyerPolishedLayout === true ? BUYER_DOWNLOAD_REVIEW_RECORD_JSON : "Download review record (JSON)"}
      </Button>
      {sealedManifestBlockedReason !== null ? (
        <>
          <p
            role="alert"
            className={cn("m-0 text-rose-700 dark:text-rose-300", OPERATOR_TYPOGRAPHY.helper)}
            data-testid="download-manifest-json-blocked-reason"
          >
            {sealedManifestBlockedReason}
          </p>
          {manifestJsonUnsealed ? (
            <>
              <RunDetailDeliverablesBlockedPrerequisiteLine
                packageSealed={false}
                testIdSuffix="download-manifest-json"
              />
              <p
                className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
                data-testid="download-manifest-json-unsealed-not-load-failure"
              >
                {MANIFEST_JSON_ACTIONS_UNSEALED_NOT_LOAD_FAILURE_LINE}
              </p>
            </>
          ) : null}
        </>
      ) : null}
      {error !== null ? (
        <p
          role="alert"
          className={cn("m-0 rounded-md border border-rose-600/40 bg-al-surface-raised px-3 py-2 text-al-text-primary dark:border-rose-700/50", OPERATOR_TYPOGRAPHY.body)}
          data-testid="download-manifest-json-error"
        >
          {error}
        </p>
      ) : null}
    </div>
  );
}
