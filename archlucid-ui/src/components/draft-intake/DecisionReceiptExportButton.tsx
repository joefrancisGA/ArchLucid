"use client";

import { Button } from "@/components/ui/button";
import { SponsorExportSendHonestyStrip } from "@/components/exports/SponsorExportSendHonestyStrip";
import { RunDetailDeliverablesBlockedPrerequisiteLine } from "@/components/runs/RunDetailDeliverablesBlockedPrerequisiteLine";
import { downloadRunDecisionReceiptJson } from "@/lib/api/downloads-blob-trigger-decision-receipt";
import { downloadDraftDecisionReceiptJson } from "@/lib/api/downloads-blob-trigger-draft-decision-receipt";
import { toApiLoadFailure } from "@/lib/api-load-failure";
import {
  type DecisionReceiptContext,
  resolveDecisionReceiptExportBlockedReason,
  triggerDecisionReceiptDownload,
} from "@/lib/decision-receipt-export";
import { DECISION_RECEIPT_EXPORT_UNSEALED_NOT_LOAD_FAILURE_LINE } from "@/lib/exports/decision-receipt-export-unsealed-not-load-failure-copy";
import { decisionReceiptMutationBlockedReason } from "@/lib/runs/decision-receipt-mutation-blocked-reason";
import {
  runCollateralExportBlockedBecauseUnsealed,
  runCollateralSealedManifestCopyBlockedReason,
} from "@/lib/runs/run-collateral-sealed-manifest-guard";
import { showError } from "@/lib/toast";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { cn } from "@/lib/utils";

export type DecisionReceiptExportButtonProps = {
  readonly context: DecisionReceiptContext;
  readonly disabled?: boolean;
  readonly manifestVersion?: string | null;
};

/** Downloads the ADR 0052 decision receipt JSON (server-audited when draft/run id is present). */
export function DecisionReceiptExportButton(props: DecisionReceiptExportButtonProps) {
  const runId = props.context.runId?.trim() ?? "";
  const draftId = props.context.draftId?.trim() ?? "";
  const citationBlockedReason = resolveDecisionReceiptExportBlockedReason(props.context);

  const sealedManifestBlockedReason =
    runId.length > 0
      ? runCollateralSealedManifestCopyBlockedReason({
          runId,
          manifestVersion: props.manifestVersion,
        })
      : null;
  const exportBlockedReason = citationBlockedReason ?? sealedManifestBlockedReason;

  if (runId.length > 0) {
    const exportBlocked = sealedManifestBlockedReason !== null;
    const decisionReceiptExportUnsealed =
      sealedManifestBlockedReason !== null &&
      runCollateralExportBlockedBecauseUnsealed({
        runId,
        manifestVersion: props.manifestVersion,
      });

    return (
      <div className="flex flex-col gap-1">
        <Button
          type="button"
          variant="outline"
          size="sm"
          disabled={props.disabled === true || exportBlocked}
          data-testid="decision-receipt-export"
          onClick={() => {
            if (exportBlocked) {
              return;
            }

            void downloadRunDecisionReceiptJson(runId).catch((error: unknown) => {
              const failure = toApiLoadFailure(error);
              const blocked = decisionReceiptMutationBlockedReason(failure);

              showError("Decision receipt", blocked ?? failure.message);
            });
          }}
        >
          Download decision receipt (JSON)
        </Button>
        {exportBlocked ? (
          <>
            <p
              role="alert"
              className={cn("m-0 text-rose-700 dark:text-rose-300", OPERATOR_TYPOGRAPHY.helper)}
              data-testid="decision-receipt-export-blocked-reason"
            >
              {exportBlockedReason}
            </p>
            {decisionReceiptExportUnsealed ? (
              <>
                <RunDetailDeliverablesBlockedPrerequisiteLine
                  packageSealed={false}
                  testIdSuffix="decision-receipt-export"
                />
                <p
                  className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
                  data-testid="decision-receipt-export-unsealed-not-load-failure"
                >
                  {DECISION_RECEIPT_EXPORT_UNSEALED_NOT_LOAD_FAILURE_LINE}
                </p>
              </>
            ) : null}
          </>
        ) : null}
        <SponsorExportSendHonestyStrip className="max-w-xl" testIdPrefix="decision-receipt-export" />
      </div>
    );
  }

  if (draftId.length > 0) {
    return (
      <div className="flex flex-col gap-2">
        <Button
          type="button"
          variant="outline"
          size="sm"
          disabled={props.disabled === true}
          data-testid="decision-receipt-export"
          onClick={() => {
            void downloadDraftDecisionReceiptJson(draftId).catch((error: unknown) => {
              showError(
                "Decision receipt",
                error instanceof Error ? error.message : "Download failed.",
              );
            });
          }}
        >
          Download decision receipt (JSON)
        </Button>
        <SponsorExportSendHonestyStrip className="max-w-xl" testIdPrefix="decision-receipt-export" />
      </div>
    );
  }

  return (
    <div className="flex flex-col gap-1">
      <Button
        type="button"
        variant="outline"
        size="sm"
        disabled={props.disabled === true || citationBlockedReason !== null}
        data-testid="decision-receipt-export"
        onClick={() => {
          triggerDecisionReceiptDownload(props.context);
        }}
      >
        Download decision receipt (JSON)
      </Button>
      {citationBlockedReason !== null ? (
        <p
          role="alert"
          className={cn("m-0 text-rose-700 dark:text-rose-300", OPERATOR_TYPOGRAPHY.helper)}
          data-testid="decision-receipt-export-blocked-reason"
        >
          {citationBlockedReason}
        </p>
      ) : null}
      <SponsorExportSendHonestyStrip className="max-w-xl" testIdPrefix="decision-receipt-export" />
    </div>
  );
}
