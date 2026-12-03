"use client";

import Link from "next/link";
import { useCallback, useState } from "react";

import { SponsorExportSendHonestyStrip } from "@/components/exports/SponsorExportSendHonestyStrip";
import { Button } from "@/components/ui/button";
import { StatusTag } from "@/components/ui/status-tag";
import { WhyDisabledCtaHint } from "@/components/usability/WhyDisabledCtaHint";
import { downloadArchitecturePackageDocx } from "@/lib/api/downloads-blob-trigger-architecture-package-docx";
import { downloadArtifactBundleZip } from "@/lib/api/downloads-blob-trigger-artifact-bundle";
import { downloadRunExportZip } from "@/lib/api/downloads-blob-trigger-run-export";
import { downloadRunPackageExport } from "@/lib/api/downloads-blob-trigger-run-package";
import {
  OPERATOR_BODY_INLINE_LINK_CLASS,
  OPERATOR_LINK,
  OPERATOR_TYPOGRAPHY,
} from "@/lib/design-tokens";
import { formatInstantForLocale } from "@/lib/locale-datetime";
import { cn } from "@/lib/utils";
import { whyDisabledSampleReviewExport } from "@/lib/why-disabled-cta";
import { runCollateralSealedManifestCopyBlockedReason } from "@/lib/runs/run-collateral-sealed-manifest-guard";
import {
  downloadPilotFirstValueReportMarkdown,
  downloadSponsorProofPackZip,
  downloadSponsorReviewPacketMarkdown,
} from "@/lib/api/pilots-collateral-download-api";
import { showError } from "@/lib/toast";
import { toApiLoadFailure } from "@/lib/api-load-failure";
import { pilotsCollateralMutationBlockedReason } from "@/lib/pilots/pilots-collateral-mutation-blocked-reason";
import { architecturePackageDocxMutationBlockedReason } from "@/lib/runs/architecture-package-docx-mutation-blocked-reason";
import { artifactBundleMutationBlockedReason } from "@/lib/runs/artifact-bundle-mutation-blocked-reason";
import { runExportZipMutationBlockedReason } from "@/lib/runs/run-export-zip-mutation-blocked-reason";
import { runPackageExportMutationBlockedReason } from "@/lib/runs/run-package-export-mutation-blocked-reason";

export type EmailRunToSponsorExportActionsProps = {
  readonly runId: string;
  readonly manifestId: string;
  readonly proofPackZipVariant: "outline" | "primary";
  readonly sponsorDocxAvailable: boolean;
  readonly curatedSampleRun: boolean;
  readonly buyerPolishedShell: boolean;
  readonly busy: boolean;
  readonly markSentBusy: boolean;
  readonly sentToSponsorUtc: string | null;
  readonly blockSponsorPdf: boolean;
  readonly blockSponsorEmailSend: boolean;
  readonly blockSponsorPdfForExecutionMode: boolean;
  readonly blockSponsorPdfForAiGate: boolean;
  readonly blockSponsorPdfForProjectedDollar: boolean;
  readonly blockSponsorPdfForRoi: boolean;
  readonly onDownloadPdf: () => Promise<void>;
  readonly onMarkSentToSponsor: () => Promise<void>;
  readonly onComposeEmailToSponsor: () => void;
};

export function EmailRunToSponsorExportActions({
  runId,
  manifestId,
  proofPackZipVariant,
  sponsorDocxAvailable,
  curatedSampleRun,
  buyerPolishedShell,
  busy,
  markSentBusy,
  sentToSponsorUtc,
  blockSponsorPdf,
  blockSponsorEmailSend,
  blockSponsorPdfForExecutionMode,
  blockSponsorPdfForAiGate,
  blockSponsorPdfForProjectedDollar,
  blockSponsorPdfForRoi,
  onDownloadPdf,
  onMarkSentToSponsor,
  onComposeEmailToSponsor,
}: EmailRunToSponsorExportActionsProps) {
  const [collateralBusy, setCollateralBusy] = useState<string | null>(null);
  const collateralExportBlockedReason = runCollateralSealedManifestCopyBlockedReason({
    runId,
    manifestVersion: manifestId,
  });

  const runCollateralDownload = useCallback(
    (key: string, download: () => Promise<void>, title: string) => {
      if (collateralExportBlockedReason !== null) {
        return;
      }

      setCollateralBusy(key);

      void download()
        .catch((error: unknown) => {
          const failure = toApiLoadFailure(error);
          const blocked =
            key === "architecture-docx"
              ? architecturePackageDocxMutationBlockedReason(failure)
              : key === "sponsor-docx"
                ? runPackageExportMutationBlockedReason(failure)
                : key === "review-bundle"
                  ? artifactBundleMutationBlockedReason(failure)
                  : key === "run-export"
                    ? runExportZipMutationBlockedReason(failure)
                    : pilotsCollateralMutationBlockedReason(failure);

          showError(title, blocked ?? failure.message);
        })
        .finally(() => {
          setCollateralBusy(null);
        });
    },
    [collateralExportBlockedReason],
  );

  return (
    <>
      <h3 className={cn("m-0 mt-5 font-semibold text-neutral-900 dark:text-neutral-100", OPERATOR_TYPOGRAPHY.cardTitle)}>
        {buyerPolishedShell ? "Primary package downloads" : "Download package"}
      </h3>

      <div className="mt-2 flex flex-wrap items-center gap-3">
        {collateralExportBlockedReason !== null ? (
          <p
            role="alert"
            className={cn("m-0 w-full text-rose-700 dark:text-rose-300", OPERATOR_TYPOGRAPHY.helper)}
            data-testid="email-run-to-sponsor-export-blocked-reason"
          >
            {collateralExportBlockedReason}
          </p>
        ) : null}
        <Button
          type="button"
          variant={proofPackZipVariant}
          disabled={collateralExportBlockedReason !== null || collateralBusy !== null}
          data-testid="email-run-to-sponsor-proof-pack-zip"
          onClick={() => {
            runCollateralDownload("proof-pack", () => downloadSponsorProofPackZip(runId), "Sponsor proof pack");
          }}
        >
          {collateralBusy === "proof-pack" ? "Downloading…" : "Download sponsor proof pack (ZIP)"}
        </Button>
        <Button
          type="button"
          variant="secondary"
          disabled={blockSponsorEmailSend}
          onClick={() => {
            onComposeEmailToSponsor();
          }}
          data-testid="email-run-to-sponsor-compose-email"
          aria-describedby={blockSponsorEmailSend ? "email-run-to-sponsor-email-block-hint" : undefined}
        >
          Compose email to sponsor
        </Button>
        <Button
          type="button"
          variant="secondary"
          disabled={busy || blockSponsorPdf}
          onClick={() => void onDownloadPdf()}
          data-testid="email-run-to-sponsor-primary-action"
          aria-describedby={blockSponsorPdf ? "email-run-to-sponsor-pdf-block-hint" : undefined}
        >
          {busy
            ? "Preparing PDF…"
            : blockSponsorPdfForExecutionMode
              ? "Execution mode blocks PDF"
              : blockSponsorPdfForAiGate
              ? "AI readiness gate blocks PDF"
              : blockSponsorPdfForProjectedDollar
                ? "ROI basis blocks PDF"
                : blockSponsorPdfForRoi
                  ? "ROI baselines required for PDF"
                  : buyerPolishedShell
                    ? "Create sponsor scorecard (PDF)"
                    : "Generate pilot scorecard package"}
        </Button>
        {sponsorDocxAvailable && !curatedSampleRun ? (
          collateralExportBlockedReason !== null ? (
            <Button variant="secondary" disabled data-testid="email-run-to-sponsor-sponsor-docx">
              Download Sponsor Export (DOCX)
            </Button>
          ) : (
            <Button
              type="button"
              variant="secondary"
              disabled={collateralBusy !== null}
              data-testid="email-run-to-sponsor-sponsor-docx"
              onClick={() => {
                runCollateralDownload(
                  "sponsor-docx",
                  () => downloadRunPackageExport(runId, "docx"),
                  "Sponsor export (DOCX)",
                );
              }}
            >
              Download Sponsor Export (DOCX)
            </Button>
          )
        ) : null}
        {sponsorDocxAvailable && curatedSampleRun ? (
          <div className="flex flex-col gap-1.5">
            <Button
              variant="secondary"
              disabled
              aria-describedby="email-run-to-sponsor-docx-disabled-hint"
              data-testid="email-run-to-sponsor-sponsor-docx"
            >
              Download Sponsor Export (DOCX)
            </Button>
            <WhyDisabledCtaHint
              id="email-run-to-sponsor-docx-disabled-hint"
              reason={whyDisabledSampleReviewExport()}
              testId="email-run-to-sponsor-docx-disabled-hint"
            />
          </div>
        ) : null}
        {sentToSponsorUtc !== null ? (
          <span className="inline-flex flex-col gap-0.5 sm:flex-row sm:items-center sm:gap-2">
            <StatusTag
              kind="ready"
              label="Sent to sponsor"
              data-testid="email-run-to-sponsor-sent-badge"
            />
            <time
              dateTime={sentToSponsorUtc}
              className={cn("text-neutral-600 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.helper)}
            >
              Recorded at {formatInstantForLocale(sentToSponsorUtc)}
            </time>
          </span>
        ) : (
          <Button
            type="button"
            variant="outline"
            size="sm"
            disabled={markSentBusy || blockSponsorEmailSend}
            onClick={() => void onMarkSentToSponsor()}
            data-testid="email-run-to-sponsor-mark-sent"
          >
            {markSentBusy ? "Recording…" : "Mark as sent to sponsor"}
          </Button>
        )}
        <span
          id="email-run-to-sponsor-email-block-hint"
          className={cn("text-neutral-600 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.helper)}
        >
          {blockSponsorEmailSend && !blockSponsorPdf
            ? "Email compose and mark-sent stay disabled until rehearsal honesty is acknowledged."
            : null}
        </span>
        <span
          id="email-run-to-sponsor-pdf-block-hint"
          className={cn("text-neutral-600 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.helper)}
        >
          {blockSponsorPdfForExecutionMode
            ? "PDF export stays disabled until execution mode is Real (or this is a labeled curated sample review)."
            : blockSponsorPdfForAiGate
            ? "PDF export stays disabled until strict AI quality readiness signals pass for this review."
            : blockSponsorPdfForProjectedDollar
              ? "PDF export stays disabled until ROI baselines are buyer-provided and projected-dollar claims are export-ready."
              : blockSponsorPdfForRoi
                ? "PDF export stays disabled until tenant ROI baselines are captured."
                : buyerPolishedShell
                  ? "PDF is the visual one-pager; Markdown is the readable summary. Download either separately."
                  : "Step 1: generate the sponsor one-pager PDF; download the Markdown narrative separately when you need editable text."}
        </span>
      </div>

      <SponsorExportSendHonestyStrip className="mt-3" testIdPrefix="email-run-to-sponsor-export" />

      <ul className={cn("m-0 mt-3 list-none space-y-1.5 p-0 text-neutral-700 dark:text-neutral-300", OPERATOR_TYPOGRAPHY.helper)}>
        <li>
          {collateralExportBlockedReason !== null ? (
            <span className="text-neutral-500 dark:text-neutral-400" data-testid="email-run-to-sponsor-secondary-link-blocked">
              {buyerPolishedShell ? "Sponsor review packet (one-click Markdown)" : "Sponsor review packet (Markdown)"} — blocked until sealed manifest verification passes
            </span>
          ) : (
            <button
              type="button"
              className={OPERATOR_BODY_INLINE_LINK_CLASS}
              data-testid="email-run-to-sponsor-sponsor-review-packet"
              disabled={collateralBusy !== null}
              onClick={() => {
                runCollateralDownload(
                  "review-packet",
                  () => downloadSponsorReviewPacketMarkdown(runId),
                  "Sponsor review packet",
                );
              }}
            >
              {buyerPolishedShell ? "Sponsor review packet (one-click Markdown)" : "Sponsor review packet (Markdown)"}
            </button>
          )}
        </li>
        <li>
          {collateralExportBlockedReason !== null ? (
            <span className="text-neutral-500 dark:text-neutral-400">
              {buyerPolishedShell ? "Sponsor value summary (Markdown)" : "First-value report (Markdown)"} — blocked until sealed manifest verification passes
            </span>
          ) : (
            <button
              type="button"
              className={OPERATOR_BODY_INLINE_LINK_CLASS}
              disabled={collateralBusy !== null}
              onClick={() => {
                runCollateralDownload(
                  "first-value",
                  () => downloadPilotFirstValueReportMarkdown(runId),
                  "First-value report",
                );
              }}
            >
              {buyerPolishedShell ? "Sponsor value summary (Markdown)" : "First-value report (Markdown)"}
            </button>
          )}
        </li>
        <li>
          {collateralExportBlockedReason !== null ? (
            <span className="text-neutral-500 dark:text-neutral-400">Architecture decision package (DOCX) — blocked until sealed manifest verification passes</span>
          ) : (
            <button
              type="button"
              className={OPERATOR_BODY_INLINE_LINK_CLASS}
              disabled={collateralBusy !== null}
              onClick={() => {
                runCollateralDownload(
                  "architecture-docx",
                  () => downloadArchitecturePackageDocx(runId),
                  "Architecture decision package",
                );
              }}
            >
              Architecture decision package (DOCX)
            </button>
          )}
        </li>
        <li>
          {collateralExportBlockedReason !== null ? (
            <span className="text-neutral-500 dark:text-neutral-400" data-testid="email-run-to-sponsor-secondary-bundle-links-blocked">
              Review bundle and audit-ready exports — blocked until sealed manifest verification passes
            </span>
          ) : (
            <>
              <button
                type="button"
                className={OPERATOR_BODY_INLINE_LINK_CLASS}
                disabled={collateralBusy !== null}
                onClick={() => {
                  runCollateralDownload(
                    "review-bundle",
                    () => downloadArtifactBundleZip(manifestId),
                    "Review bundle",
                  );
                }}
              >
                Review bundle (ZIP)
              </button>
              {" · "}
              <button
                type="button"
                className={OPERATOR_BODY_INLINE_LINK_CLASS}
                disabled={collateralBusy !== null}
                onClick={() => {
                  runCollateralDownload(
                    "run-export",
                    () => downloadRunExportZip(runId),
                    "Review export",
                  );
                }}
              >
                {buyerPolishedShell ? "Audit-ready review export (ZIP)" : "Architecture review export (ZIP)"}
              </button>
              {" · "}
              {buyerPolishedShell ? null : (
                <>
                  <Link className={OPERATOR_BODY_INLINE_LINK_CLASS} href="/insights/architecture-scorecard">
                    In-product pilot scorecard
                  </Link>
                  {" · "}
                </>
              )}
              <a className={OPERATOR_BODY_INLINE_LINK_CLASS} href="#artifacts-exports">
                {buyerPolishedShell ? "More export options on this review page" : "Artifacts &amp; exports on this page"}
              </a>
            </>
          )}
        </li>
      </ul>
    </>
  );
}
