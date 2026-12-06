"use client";

import { cn } from "@/lib/utils";
import type { ReactNode } from "react";
import { useCallback, useEffect, useRef, useState } from "react";

import Link from "next/link";
import { usePathname, useRouter, useSearchParams } from "next/navigation";
import { commitHrefIfChanged } from "@/lib/navigation/replace-if-href-changed";

import { CommitRunButton } from "@/components/CommitRunButton";
import { FinalizeSkippedMustStrip } from "@/components/reviews/FinalizeSkippedMustStrip";
import { ExportFormatWhenToUseHint } from "@/components/ExportFormatWhenToUseHint";
import { SponsorExportSendHonestyStrip } from "@/components/exports/SponsorExportSendHonestyStrip";
import { CopyIdButton } from "@/components/CopyIdButton";
import { InAppHelpLink } from "@/components/InAppHelpLink";
import { ContextualHelp } from "@/components/ContextualHelp";
import { StatusTag } from "@/components/ui/status-tag";
import { GovernanceStatusTag } from "@/components/governance/GovernanceStatusTag";
import { degradedExecutionAgentsTooltip } from "@/lib/runs/degraded-execution-agents-tooltip";
import { useProductionEvalChrome } from "@/hooks/useProductionDeskChrome";
import { CORE_PILOT_PATH_STREAMLINED_LABELS, isStreamlinedCorePilotPath } from "@/lib/vocabulary/core-pilot-path-vocabulary";
import { useNavCommittedArchitectureReview } from "@/components/operator/OperatorNavAuthorityProvider";
import type { FinalizeReadinessBlock } from "@/types/finalize-readiness";
import { RunStatusBadge } from "@/components/runs/RunStatusBadge";
import { StructuralExecutionModeBadge } from "@/components/StructuralExecutionModeBadge";
import { Button } from "@/components/ui/button";
import { Download } from "lucide-react";
import { EXPORT_FORMAT_DOCX, EXPORT_FORMAT_PDF } from "@/lib/export-format-when-to-use";
import { RUN_PACKAGE_EXPORT_LABELS } from "@/lib/i18n";
import { downloadRunSummaryExport, runSummaryExportMutationBlockedReason } from "@/lib/api/run-summary-export-api";
import { toApiLoadFailure } from "@/lib/api-load-failure";
import { runCollateralSealedManifestCopyBlockedReason } from "@/lib/runs/run-collateral-sealed-manifest-guard";
import { runPackageExportMutationBlockedReason } from "@/lib/runs/run-package-export-mutation-blocked-reason";
import {
  SAMPLE_REVIEW_EXPORT_UNAVAILABLE_HINT} from "@/lib/api/downloads-api";
import { downloadRunPackageExport } from "@/lib/api/downloads-blob-trigger-run-package";
import { showError } from "@/lib/toast";
import {
  MARKETING_TYPOGRAPHY,
  OPERATOR_DISCLOSURE_TRIGGER_CLASS,
  OPERATOR_LINK,
  OPERATOR_NAV_GROUP_LABEL,
  OPERATOR_TYPOGRAPHY} from "@/lib/design-tokens";
import {
  parseRunDetailBuyerSponsorBriefExportsOpenFromSearch,
  RUN_DETAIL_BUYER_SPONSOR_BRIEF_EXPORTS_OPEN_PARAM,
  runDetailBuyerSponsorBriefExportsDisclosureHrefFromSearch} from "@/lib/runs/run-detail-buyer-sponsor-brief-exports-disclosure-url";
import type { RunSummary } from "@/types/authority";
import type { TransparencyTrail } from "@/types/feasibility-verdict";
import { parseNestedReviewDeskFromPathname } from "@/lib/architecture/review-url-state-pathname";
import { buildReviewDetailTabHref } from "@/lib/review-detail-workspace-tabs";

/** Shown instead of a live download link when the page is rendering curated sample data (no backend-persisted review). */
function BuyerSponsorBriefExports({
  runId,
  usedStaticDemoRun,
  manifestVersionForGuard}: {
  runId: string;
  usedStaticDemoRun: boolean;
  manifestVersionForGuard?: string | null;
}) {
  const pathname = usePathname() ?? "/";
  const searchParams = useSearchParams();
  const urlSponsorBriefExportsOpen = parseRunDetailBuyerSponsorBriefExportsOpenFromSearch(
    searchParams.get(RUN_DETAIL_BUYER_SPONSOR_BRIEF_EXPORTS_OPEN_PARAM),
  );
  const [sponsorBriefExportsOpen, setSponsorBriefExportsOpenState] = useState(() =>
    parseRunDetailBuyerSponsorBriefExportsOpenFromSearch(null),
  );
  const sponsorBriefExportsOpenRef = useRef(sponsorBriefExportsOpen);
  sponsorBriefExportsOpenRef.current = sponsorBriefExportsOpen;

  const syncSponsorBriefExportsOpenToUrl = useCallback(
    (open: boolean) => {
      commitHrefIfChanged(
        runDetailBuyerSponsorBriefExportsDisclosureHrefFromSearch(window.location.search.slice(1), open, pathname),
        { notify: false },
      );
    },
    [pathname],
  );

  const setSponsorBriefExportsOpen = useCallback(
    (open: boolean) => {
      if (sponsorBriefExportsOpenRef.current === open) {
        return;
      }

      sponsorBriefExportsOpenRef.current = open;
      setSponsorBriefExportsOpenState(open);
      syncSponsorBriefExportsOpenToUrl(open);
    },
    [syncSponsorBriefExportsOpenToUrl],
  );

  useEffect(() => {
    const syncSponsorBriefExportsOpenFromUrl = (): void => {
      const next = parseRunDetailBuyerSponsorBriefExportsOpenFromSearch(
        new URLSearchParams(window.location.search).get(RUN_DETAIL_BUYER_SPONSOR_BRIEF_EXPORTS_OPEN_PARAM),
      );

      if (sponsorBriefExportsOpenRef.current === next) {
        return;
      }

      sponsorBriefExportsOpenRef.current = next;
      setSponsorBriefExportsOpenState(next);
    };

    syncSponsorBriefExportsOpenFromUrl();
    window.addEventListener("popstate", syncSponsorBriefExportsOpenFromUrl);

    return () => {
      window.removeEventListener("popstate", syncSponsorBriefExportsOpenFromUrl);
    };
  }, []);

  useEffect(() => {
    if (sponsorBriefExportsOpenRef.current === urlSponsorBriefExportsOpen) {
      return;
    }

    sponsorBriefExportsOpenRef.current = urlSponsorBriefExportsOpen;
    setSponsorBriefExportsOpenState(urlSponsorBriefExportsOpen);
  }, [urlSponsorBriefExportsOpen]);

  return (
    <details
      className="text-right"
      open={sponsorBriefExportsOpen}
    >
      <summary
        onClick={(event) => {
          event.preventDefault();
          setSponsorBriefExportsOpen(!sponsorBriefExportsOpenRef.current);
        }}
        className={cn("cursor-pointer list-none marker:content-none", OPERATOR_DISCLOSURE_TRIGGER_CLASS, OPERATOR_LINK.nav)}>
        Download sponsor brief
      </summary>
      <div className="mt-2">
        <RunPackageExportButtons
          runId={runId}
          usedStaticDemoRun={usedStaticDemoRun}
          manifestVersionForGuard={manifestVersionForGuard}
        />
      </div>
    </details>
  );
}

function DisabledExportButton({ label }: { label: string }) {
  return (
    <Button variant="outline" size="sm" disabled aria-describedby="run-detail-package-export-disabled-hint">
      <Download className="mr-2 h-4 w-4" />
      {label}
    </Button>
  );
}

function RunPackageExportButtons({
  runId,
  usedStaticDemoRun,
  manifestVersionForGuard}: {
  runId: string;
  usedStaticDemoRun: boolean;
  manifestVersionForGuard?: string | null;
}) {
  const sealedManifestBlockedReason = runCollateralSealedManifestCopyBlockedReason({
    runId,
    manifestVersion: manifestVersionForGuard});

  if (usedStaticDemoRun) {
    return (
      <div className="mt-1 flex flex-col gap-2">
        <div className="flex flex-wrap gap-2">
          <DisabledExportButton label={EXPORT_FORMAT_DOCX.label} />
          <DisabledExportButton label={EXPORT_FORMAT_PDF.label} />
          <DisabledExportButton label={RUN_PACKAGE_EXPORT_LABELS.html} />
          <DisabledExportButton label="Download Sponsor Report" />
        </div>
        <p
          id="run-detail-package-export-disabled-hint"
          className={cn("m-0 max-w-xs text-neutral-600 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.helper)}
        >
          {SAMPLE_REVIEW_EXPORT_UNAVAILABLE_HINT}
        </p>
      </div>
    );
  }

  if (sealedManifestBlockedReason !== null) {
    return (
      <div className="mt-1 flex flex-col gap-2">
        <div className="flex flex-wrap gap-2">
          <DisabledExportButton label={EXPORT_FORMAT_DOCX.label} />
          <DisabledExportButton label={EXPORT_FORMAT_PDF.label} />
          <DisabledExportButton label={RUN_PACKAGE_EXPORT_LABELS.html} />
          <DisabledExportButton label="Download Sponsor Report" />
        </div>
        <p
          id="run-detail-package-export-disabled-hint"
          className={cn("m-0 max-w-xs text-neutral-600 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.helper)}
        >
          {sealedManifestBlockedReason}
        </p>
      </div>
    );
  }

  return (
    <RunPackageExportButtonsLive runId={runId} />
  );
}

function RunPackageExportButtonsLive({ runId }: { runId: string }) {
  const [busyFormat, setBusyFormat] = useState<"docx" | "pdf" | "html" | "summary" | null>(null);

  const onDownload = useCallback(
    (format: "docx" | "pdf" | "html") => {
      setBusyFormat(format);

      void downloadRunPackageExport(runId, format)
        .catch((error: unknown) => {
          const failure = toApiLoadFailure(error);
          const blocked = runPackageExportMutationBlockedReason(failure);

          showError(RUN_PACKAGE_EXPORT_LABELS[format], blocked ?? failure.message);
        })
        .finally(() => {
          setBusyFormat(null);
        });
    },
    [runId],
  );

  const onDownloadSponsorSummary = useCallback(() => {
    setBusyFormat("summary");

    void downloadRunSummaryExport(runId)
      .catch((error: unknown) => {
        const failure = toApiLoadFailure(error);
        const blocked = runSummaryExportMutationBlockedReason(failure);

        showError("Download Sponsor Report", blocked ?? failure.message);
      })
      .finally(() => {
        setBusyFormat(null);
      });
  }, [runId]);

  return (
    <div className="mt-1 flex flex-col gap-2">
      <div className="flex flex-wrap gap-2">
        <div className="flex max-w-[14rem] flex-col gap-1">
          <Button
            type="button"
            variant="outline"
            size="sm"
            disabled={busyFormat !== null}
            onClick={() => onDownload("docx")}
          >
            <Download className="mr-2 h-4 w-4" />
            {busyFormat === "docx" ? "Downloading…" : EXPORT_FORMAT_DOCX.label}
          </Button>
          <ExportFormatWhenToUseHint format="docx" />
        </div>
        <div className="flex max-w-[14rem] flex-col gap-1">
          <Button
            type="button"
            variant="outline"
            size="sm"
            disabled={busyFormat !== null}
            onClick={() => onDownload("pdf")}
          >
            <Download className="mr-2 h-4 w-4" />
            {busyFormat === "pdf" ? "Downloading…" : EXPORT_FORMAT_PDF.label}
          </Button>
          <ExportFormatWhenToUseHint format="pdf" />
        </div>
        <Button
          type="button"
          variant="outline"
          size="sm"
          disabled={busyFormat !== null}
          onClick={() => onDownload("html")}
        >
          <Download className="mr-2 h-4 w-4" />
          {busyFormat === "html" ? "Downloading…" : RUN_PACKAGE_EXPORT_LABELS.html}
        </Button>
        <Button
          type="button"
          variant="outline"
          size="sm"
          disabled={busyFormat !== null}
          onClick={onDownloadSponsorSummary}
        >
          <Download className="mr-2 h-4 w-4" />
          {busyFormat === "summary" ? "Downloading…" : "Download Sponsor Report"}
        </Button>
      </div>
      <SponsorExportSendHonestyStrip className="max-w-xl" testIdPrefix="run-detail-header-export" />
    </div>
  );
}

export type RunDetailPageHeaderProps = {
  runSummary: RunSummary;
  runId: string;
  /** Shown with copy affordance when the review has a finalized manifest. */
  manifestId?: string | null;
  headline: string;
  hasGoldenManifest: boolean;
  executionFlavorBuyerSummary?: string | null;
  /**
   * Buyer-polished: approval gate label mapped for display (for example Passed → Approved with monitoring).
   */
  buyerGovernanceApprovalLabel?: string | null;
  /** Buyer-polished: one sentence beside the finalized pipeline pill. */
  buyerHeaderStatusCaption?: string | null;
  commitBlockedReason?: string | null;
  /** Structured finalize gate blocks from SSR or the unified readiness API. */
  commitBlockedBlocks?: readonly FinalizeReadinessBlock[];
  /** Open approval alerts linked to this review (TB-107). */
  hasGovernanceWarnings?: boolean;
  /** True when this page rendered curated sample data instead of a backend-persisted review (no exportable run). */
  usedStaticDemoRun?: boolean;
  /** Demote finalize to outline when the summary header owns the single primary CTA (TB-618). */
  demoteFinalizeButton?: boolean;
  readonly transparencyTrail?: TransparencyTrail | null;
  /** Optional caller-owned approval content rendered in the header action slot. */
  readonly approvalSlot?: ReactNode;
};

/**
 * Run detail header: title, derived pipeline cues, finalize affordance (operators), buyer read-only finalization cues.
 */
export function RunDetailPageHeader({
  runSummary,
  runId,
  manifestId,
  headline,
  hasGoldenManifest,
  executionFlavorBuyerSummary,
  buyerGovernanceApprovalLabel,
  buyerHeaderStatusCaption,
  commitBlockedReason,
  commitBlockedBlocks = [],
  hasGovernanceWarnings,
  usedStaticDemoRun = false,
  demoteFinalizeButton = false,
  transparencyTrail = null,
  approvalSlot}: RunDetailPageHeaderProps) {
  const pathname = usePathname() ?? "";
  const buyerPolishedShell = useProductionEvalChrome();
  const hasCommittedArchitectureReview = useNavCommittedArchitectureReview();
  const streamlinedPilotPath = isStreamlinedCorePilotPath(hasCommittedArchitectureReview);
  const approvalStatusLabel = streamlinedPilotPath
    ? CORE_PILOT_PATH_STREAMLINED_LABELS.reviewApproval
    : "Approval";
  const approvalCheckLabel = streamlinedPilotPath
    ? CORE_PILOT_PATH_STREAMLINED_LABELS.approvalCheck
    : "Approval check";
  const reviewWarningsLabel = streamlinedPilotPath
    ? CORE_PILOT_PATH_STREAMLINED_LABELS.reviewWarnings
    : "Review warnings";
  const finalizedBuyerChrome = buyerPolishedShell === true && hasGoldenManifest === true;
  const showExecutionFlavorOperator =
    Boolean(executionFlavorBuyerSummary) && buyerPolishedShell !== true;
  const trimmedManifestId = (manifestId ?? "").trim();
  const manifestVersionForExportGuard = hasGoldenManifest && trimmedManifestId.length > 0 ? trimmedManifestId : null;
  const showOperatorIdentifiers = buyerPolishedShell !== true;
  const nestedDesk = parseNestedReviewDeskFromPathname(pathname);
  const trustEvidenceArchitectureId =
    nestedDesk !== null && nestedDesk.reviewRunId.trim() === runId.trim()
      ? nestedDesk.architectureId
      : null;
  const trustEvidenceBasisHref = buildReviewDetailTabHref(runId, "evidence", {
    architectureId: trustEvidenceArchitectureId,
    hash: "#trust-evidence",
  });

  return (
    <header className="mb-6 space-y-4 border-b border-neutral-200 pb-6 dark:border-neutral-800">
      <div className="flex flex-col gap-3 sm:flex-row sm:items-start sm:justify-between">
        <div className="min-w-0 space-y-2">
          <div className="flex flex-wrap items-start gap-2">
            <div className="flex min-w-0 flex-1 flex-col gap-1">
              <div className="flex min-w-0 flex-1 flex-wrap items-center gap-2">
                <h1 className={cn("m-0 flex min-w-0 flex-1 items-center text-neutral-900 dark:text-neutral-100", MARKETING_TYPOGRAPHY.heroTitle)}>
                  {headline}
                  {runSummary.idempotencyReplayed && buyerPolishedShell !== true ? (
                    <StatusTag kind="in-progress" label="Replayed" className="ml-2" />
                  ) : null}
                </h1>
                {buyerPolishedShell === true && finalizedBuyerChrome === true ? (
                <RunStatusBadge run={runSummary} finalizeHonesty={{ transparencyTrail }} />
                ) : null}
              </div>
              {buyerPolishedShell === true && finalizedBuyerChrome === true && buyerHeaderStatusCaption ? (
                <p className={cn("m-0 max-w-3xl leading-snug text-neutral-600 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.helper)}>
                  {buyerHeaderStatusCaption}
                </p>
              ) : null}
            </div>
            <div className="flex shrink-0 items-center gap-1.5">
              {approvalSlot}
              <InAppHelpLink helpSlug="first-architecture-review" label="Architecture review steps — guide" />
            </div>
          </div>
          {buyerPolishedShell === true && executionFlavorBuyerSummary ? (
            <>
              <p className={cn("m-0 max-w-3xl leading-relaxed text-neutral-600 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.body)}>
                {executionFlavorBuyerSummary}
              </p>
              <p className={cn("m-0 mt-1 max-w-3xl leading-relaxed text-neutral-500 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.helper)}>
                In production, workflows and evidence sources follow your tenant configuration.
              </p>
              <p className={cn("m-0 mt-2 inline-flex max-w-3xl flex-wrap items-center gap-2 rounded-md border border-neutral-200 bg-al-surface-raised px-3 py-2 font-medium dark:border-neutral-800", OPERATOR_TYPOGRAPHY.body)}>
                <span>Traceable evidence and audit-ready history</span>
                <Link href={trustEvidenceBasisHref} className={cn("font-semibold", OPERATOR_LINK.nav)}>
                  View evidence basis
                </Link>
              </p>
            </>
          ) : null}
          {showExecutionFlavorOperator ? (
            <p className={cn("m-0 max-w-3xl leading-relaxed text-neutral-600 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.body)}>
              {executionFlavorBuyerSummary}
            </p>
          ) : null}
          {runSummary.runDegradedExecution === true ||
          !(buyerPolishedShell === true && finalizedBuyerChrome === true) ? (
            <div className="flex flex-wrap items-center gap-2">
              {!(buyerPolishedShell === true && finalizedBuyerChrome === true) ? (
                <RunStatusBadge run={runSummary} finalizeHonesty={{ transparencyTrail }} />
              ) : null}
              {runSummary.runDegradedExecution === true ? (
                <StatusTag
                  kind="needs-attention"
                  label="Degraded execution"
                  title={degradedExecutionAgentsTooltip(runSummary.degradedExecutionAgents)}
                />
              ) : null}
              {buyerPolishedShell !== true ? (
                <StructuralExecutionModeBadge structuralExecutionMode={runSummary.structuralExecutionMode} />
              ) : null}
            </div>
          ) : null}
          {showOperatorIdentifiers ? (
            <div
              className={cn("flex flex-wrap items-center gap-x-4 gap-y-1 text-neutral-600 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.helper)}
              data-testid="run-detail-header-identifiers"
            >
              <span className="inline-flex min-w-0 items-center gap-1">
                <span className="font-medium text-neutral-700 dark:text-neutral-300">Review ID</span>
                <code className="break-all font-mono">{runId}</code>
                <CopyIdButton value={runId} aria-label="Copy review ID" />
              </span>
              <span className="inline-flex min-w-0 items-center gap-1">
                <span className="font-medium text-neutral-700 dark:text-neutral-300">Review record ID</span>
                {trimmedManifestId.length > 0 ? (
                  <>
                    <code className="break-all font-mono">{trimmedManifestId}</code>
                    <CopyIdButton value={trimmedManifestId} aria-label="Copy review record ID" />
                  </>
                ) : (
                  <span>Review record ID was not stored.</span>
                )}
              </span>
            </div>
          ) : null}
        </div>
        {buyerPolishedShell === true ? (
          finalizedBuyerChrome === true ? (
            <div className="flex shrink-0 flex-col items-end gap-2 text-right">
              {buyerGovernanceApprovalLabel !== null &&
              buyerGovernanceApprovalLabel !== undefined &&
              buyerGovernanceApprovalLabel.trim().length > 0 ? (
                <div className="flex flex-col items-end gap-1">
                  <p className={cn("m-0", OPERATOR_NAV_GROUP_LABEL)}>
                    {approvalStatusLabel}
                  </p>
                  <GovernanceStatusTag
                    status={buyerGovernanceApprovalLabel.trim()}
                    className={cn("font-semibold normal-case tracking-normal", OPERATOR_TYPOGRAPHY.helper)}
                  />
                </div>
              ) : (
                <p className={cn("m-0 font-semibold text-neutral-950 dark:text-neutral-50", OPERATOR_TYPOGRAPHY.body)}>Finalized package</p>
              )}
              {hasGoldenManifest ? (
                <BuyerSponsorBriefExports
                  runId={runId}
                  usedStaticDemoRun={usedStaticDemoRun}
                  manifestVersionForGuard={manifestVersionForExportGuard}
                />
              ) : null}
            </div>
          ) : (
            <div id="finalize-review" className="flex shrink-0 scroll-mt-24 flex-col gap-1.5">
              <div className={cn("m-0 flex items-center gap-1.5 font-medium text-neutral-700 dark:text-neutral-300", OPERATOR_TYPOGRAPHY.helper)}>
                Finalize review
                <ContextualHelp helpKey="commit-manifest" />
              </div>
              {hasGovernanceWarnings === true ? (
                <StatusTag
                  kind="needs-attention"
                  label={reviewWarningsLabel}
                  data-testid="run-detail-commit-governance-warning-badge"
                />
              ) : null}
              {!hasGoldenManifest ? <FinalizeSkippedMustStrip transparencyTrail={transparencyTrail} /> : null}
              <CommitRunButton
                runId={runId}
                disabled={hasGoldenManifest}
                commitBlockedReason={commitBlockedReason}
                commitBlockedBlocks={commitBlockedBlocks}
                buttonVariant={demoteFinalizeButton ? "outline" : "primary"}
              />
              {hasGoldenManifest ? (
                <BuyerSponsorBriefExports
                  runId={runId}
                  usedStaticDemoRun={usedStaticDemoRun}
                  manifestVersionForGuard={manifestVersionForExportGuard}
                />
              ) : null}
              <div className={cn("m-0 flex items-center gap-1.5 text-neutral-600 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.helper)}>
                <span className="whitespace-nowrap">{approvalStatusLabel}</span>
                <ContextualHelp helpKey="governance-gate" placement="left" />
              </div>
            </div>
          )
        ) : (
          <div className="flex shrink-0 flex-col gap-1.5">
            <div className={cn("m-0 flex items-center gap-1.5 font-medium text-neutral-700 dark:text-neutral-300", OPERATOR_TYPOGRAPHY.helper)}>
              Finalize
              <ContextualHelp helpKey="commit-manifest" />
            </div>
            {hasGovernanceWarnings === true ? (
              <StatusTag
                kind="needs-attention"
                label={reviewWarningsLabel}
                data-testid="run-detail-commit-governance-warning-badge"
              />
            ) : null}
            {!hasGoldenManifest ? <FinalizeSkippedMustStrip transparencyTrail={transparencyTrail} /> : null}
            <CommitRunButton
              runId={runId}
              disabled={hasGoldenManifest}
              commitBlockedReason={commitBlockedReason}
              commitBlockedBlocks={commitBlockedBlocks}
              buttonVariant={demoteFinalizeButton ? "outline" : "primary"}
            />
            {hasGoldenManifest ? (
              <RunPackageExportButtons
                runId={runId}
                usedStaticDemoRun={usedStaticDemoRun}
                manifestVersionForGuard={manifestVersionForExportGuard}
              />
            ) : null}
            <div className={cn("m-0 flex items-center gap-1.5 text-neutral-600 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.helper)}>
              <span className="whitespace-nowrap">{approvalCheckLabel}</span>
              <ContextualHelp helpKey="governance-gate" placement="left" />
            </div>
          </div>
        )}
      </div>
    </header>
  );
}
