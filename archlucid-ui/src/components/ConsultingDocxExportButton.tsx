"use client";

import { useState, type ReactNode } from "react";

import { Loader2 } from "lucide-react";

import { useOperatorNavAuthority } from "@/components/operator/OperatorNavAuthorityProvider";
import { Button } from "@/components/ui/button";
import { SponsorExportSendHonestyStrip } from "@/components/exports/SponsorExportSendHonestyStrip";
import { RunDetailDeliverablesBlockedPrerequisiteLine } from "@/components/runs/RunDetailDeliverablesBlockedPrerequisiteLine";
import { downloadConsultingArchitectureReportDocx } from "@/lib/api";
import { toApiLoadFailure } from "@/lib/api-load-failure";
import { consultingDocxMutationBlockedReason } from "@/lib/compare/consulting-docx-mutation-blocked-reason";
import {
  CONSULTING_DOCX_EXPORT_PERMISSION,
  principalHasPermission,
} from "@/lib/current-principal";
import { recordFirstExportOpenedOnce } from "@/lib/first-tenant-funnel-telemetry";
import { showError } from "@/lib/toast";

import { CONSULTING_DOCX_EXPORT_FINALIZE_NOT_LOAD_FAILURE_LINE } from "@/lib/exports/consulting-docx-export-finalize-not-load-failure-copy";
import {
  runCollateralExportBlockedBecauseUnsealed,
  runCollateralSealedManifestCopyBlockedReason,
} from "@/lib/runs/run-collateral-sealed-manifest-guard";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { cn } from "@/lib/utils";

export type ConsultingDocxExportButtonProps = {
  runId: string;
  readonly manifestVersion?: string | null;
  /** FND-116 deliverables authority hold (shared with golden manifest / ZIP exports). */
  readonly deliverablesExportBlockedReason?: string | null;
};

/**
 * Consulting-template DOCX export (requires `export:consulting-docx` on `/me`). POSTs through the proxy and saves the
 * file in the browser; API policies remain authoritative (403 when permission missing server-side).
 */
export function ConsultingDocxExportButton(props: ConsultingDocxExportButtonProps): ReactNode {
  const { runId, manifestVersion = null } = props;
  const { currentPrincipal } = useOperatorNavAuthority();
  const [busy, setBusy] = useState(false);
  const sealedManifestBlockedReason = runCollateralSealedManifestCopyBlockedReason({
    runId,
    manifestVersion,
  });
  const deliverablesBlockedReason = props.deliverablesExportBlockedReason?.trim() ?? "";
  const exportBlockedReason =
    deliverablesBlockedReason.length > 0 ? deliverablesBlockedReason : sealedManifestBlockedReason;

  if (!principalHasPermission(currentPrincipal, CONSULTING_DOCX_EXPORT_PERMISSION)) {
    return null;
  }

  async function onExport(): Promise<void> {
    if (exportBlockedReason !== null) {
      return;
    }

    recordFirstExportOpenedOnce();
    setBusy(true);

    try {
      await downloadConsultingArchitectureReportDocx(runId);
    } catch (e) {
      const failure = toApiLoadFailure(e);
      const blocked = consultingDocxMutationBlockedReason(failure);

      showError("Could not export consulting DOCX", blocked ?? failure.message);
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="flex flex-col gap-1">
      <Button
        type="button"
        variant="outline"
        size="sm"
        disabled={busy || exportBlockedReason !== null}
        aria-busy={busy}
        onClick={() => void onExport()}
        data-testid="consulting-docx-export-button"
        className="inline-flex items-center gap-2"
      >
        {busy ? <Loader2 className="h-4 w-4 shrink-0 animate-spin" aria-hidden /> : null}
        Export to DOCX
      </Button>
      {exportBlockedReason !== null ? (
        <>
          <p
            role="alert"
            className={cn("m-0 text-rose-700 dark:text-rose-300", OPERATOR_TYPOGRAPHY.helper)}
            data-testid="consulting-docx-export-blocked-reason"
          >
            {exportBlockedReason}
          </p>
          {deliverablesBlockedReason.length === 0
            && runCollateralExportBlockedBecauseUnsealed({ runId, manifestVersion }) ? (
            <RunDetailDeliverablesBlockedPrerequisiteLine
              packageSealed={false}
              testIdSuffix="consulting-docx"
            />
          ) : null}
          <p
            className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
            data-testid="consulting-docx-export-finalize-not-load-failure"
          >
            {CONSULTING_DOCX_EXPORT_FINALIZE_NOT_LOAD_FAILURE_LINE}
          </p>
        </>
      ) : null}
      <SponsorExportSendHonestyStrip className="max-w-xl" testIdPrefix="consulting-docx-export" />
    </div>
  );
}
