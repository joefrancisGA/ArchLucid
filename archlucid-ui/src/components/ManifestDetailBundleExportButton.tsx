"use client";

import { useCallback, useState } from "react";

import { Button } from "@/components/ui/button";
import { SponsorExportSendHonestyStrip } from "@/components/exports/SponsorExportSendHonestyStrip";
import { RunDetailDeliverablesBlockedPrerequisiteLine } from "@/components/runs/RunDetailDeliverablesBlockedPrerequisiteLine";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { RUN_DETAIL_MANIFEST_BUNDLE_EXPORT_FINALIZE_NOT_LOAD_FAILURE_LINE } from "@/lib/runs/run-detail-manifest-bundle-export-finalize-not-load-failure-copy";
import { cn } from "@/lib/utils";
import { downloadArtifactBundleZip } from "@/lib/api/downloads-blob-trigger-artifact-bundle";
import { artifactBundleMutationBlockedReason } from "@/lib/runs/artifact-bundle-mutation-blocked-reason";
import {
  runCollateralExportBlockedBecauseUnsealed,
  runCollateralSealedManifestCopyBlockedReason,
} from "@/lib/runs/run-collateral-sealed-manifest-guard";
import { toApiLoadFailure } from "@/lib/api-load-failure";
import { showError } from "@/lib/toast";

type ManifestDetailBundleExportButtonProps = {
  readonly manifestId: string;
  readonly runId: string;
  readonly label: string;
  readonly variant?: "primary" | "outline" | "secondary";
  readonly size?: "sm" | "default";
};

/** Programmatic bundle ZIP export for sealed-record detail headers (wave 47). */
export function ManifestDetailBundleExportButton(props: ManifestDetailBundleExportButtonProps) {
  const { manifestId, runId, label, variant = "primary", size = "sm" } = props;
  const [busy, setBusy] = useState(false);
  const trimmedRunId = runId.trim();
  const trimmedManifestId = manifestId.trim();
  const blockedReason = runCollateralSealedManifestCopyBlockedReason({
    runId: trimmedRunId,
    manifestVersion: trimmedManifestId,
  });
  const manifestDetailBundleExportUnsealed = runCollateralExportBlockedBecauseUnsealed({
    runId: trimmedRunId,
    manifestVersion: trimmedManifestId,
  });

  const onDownload = useCallback(() => {
    if (blockedReason !== null) {
      return;
    }

    setBusy(true);

    void downloadArtifactBundleZip(manifestId)
      .catch((error: unknown) => {
        const failure = toApiLoadFailure(error);
        const blocked = artifactBundleMutationBlockedReason(failure);

        showError("Bundle download", blocked ?? failure.message);
      })
      .finally(() => {
        setBusy(false);
      });
  }, [blockedReason, manifestId]);

  if (blockedReason !== null) {
    return (
      <div className="flex flex-col gap-2">
        <Button variant={variant} size={size} disabled data-testid="manifest-detail-bundle-export-blocked">
          {label}
        </Button>
        <p
          role="alert"
          className={cn("m-0 text-rose-700 dark:text-rose-300", OPERATOR_TYPOGRAPHY.helper)}
          data-testid="manifest-detail-bundle-export-blocked-reason"
        >
          {blockedReason}
        </p>
        {manifestDetailBundleExportUnsealed ? (
          <RunDetailDeliverablesBlockedPrerequisiteLine
            packageSealed={false}
            testIdSuffix="manifest-detail-bundle"
          />
        ) : null}
        <p
          className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
          data-testid="manifest-detail-bundle-export-finalize-not-load-failure"
        >
          {RUN_DETAIL_MANIFEST_BUNDLE_EXPORT_FINALIZE_NOT_LOAD_FAILURE_LINE}
        </p>
        <SponsorExportSendHonestyStrip className="max-w-xl" testIdPrefix="manifest-detail-bundle-export" />
      </div>
    );
  }

  return (
    <div className="flex flex-col gap-2">
      <Button
        type="button"
        variant={variant}
        size={size}
        disabled={busy}
        data-testid="manifest-detail-bundle-export"
        onClick={onDownload}
      >
        {busy ? "Downloading…" : label}
      </Button>
      <SponsorExportSendHonestyStrip className="max-w-xl" testIdPrefix="manifest-detail-bundle-export" />
    </div>
  );
}
