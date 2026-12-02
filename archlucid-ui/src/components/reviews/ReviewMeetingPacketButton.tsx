"use client";

import { cn } from "@/lib/utils";
import { usePathname, useSearchParams } from "next/navigation";
import { useCallback, useEffect, useRef, useState, type ReactElement, type SetStateAction } from "react";

import { resolveLibOpenReviewHref } from "@/lib/architecture/lib-open-review-href";
import { buildReviewWorkspaceRouteHref } from "@/lib/architecture/review-workspace-route";
import { commitHrefIfChanged } from "@/lib/navigation/replace-if-href-changed";

import { Button } from "@/components/ui/button";
import { SponsorExportSendHonestyStrip } from "@/components/exports/SponsorExportSendHonestyStrip";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
  DialogTrigger,
} from "@/components/ui/dialog";
import { downloadRunPackageExport } from "@/lib/api/downloads-blob-trigger-run-package";
import { toApiLoadFailure } from "@/lib/api-load-failure";
import type { RunPackageExportFormat } from "@/lib/api/downloads-blob-urls";
import { runPackageExportMutationBlockedReason } from "@/lib/runs/run-package-export-mutation-blocked-reason";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { buildPackagePrintPath } from "@/lib/package-print-view";
import {
  PACKAGE_PRINT_MEETING_CAPTURE_SECTION_ID,
} from "@/lib/reviews/review-meeting-capture-export";
import {
  parseReviewMeetingPacketOpenFromSearch,
  REVIEW_MEETING_PACKET_OPEN_PARAM,
  reviewMeetingPacketPanelsHrefFromSearch,
} from "@/lib/reviews/review-meeting-packet-panels-url";
import { REVIEW_MEETING_PACKET_EXPORT_FINALIZE_NOT_LOAD_FAILURE_LINE } from "@/lib/reviews/review-meeting-packet-export-finalize-not-load-failure-copy";
import { REVIEW_MEETING_PACKET_WORKING_VIEW_NOT_PACKET_ARTIFACT_LINE } from "@/lib/reviews/review-meeting-packet-working-view-not-packet-artifact-copy";
import { reviewMeetingPacketStepRequiresWorkingViewHonesty } from "@/lib/reviews/review-meeting-packet-working-view-step-ids";
import { RunDetailDeliverablesBlockedPrerequisiteLine } from "@/components/runs/RunDetailDeliverablesBlockedPrerequisiteLine";
import {
  runCollateralExportBlockedBecauseUnsealed,
  runCollateralSealedManifestCopyBlockedReason,
} from "@/lib/runs/run-collateral-sealed-manifest-guard";
import { showError } from "@/lib/toast";

export type ReviewMeetingPacketStep = {
  readonly id: string;
  readonly label: string;
  readonly description: string;
  readonly href?: string;
  readonly downloadLabel?: string;
  readonly exportFormat?: RunPackageExportFormat;
};

export type ReviewMeetingPacketButtonProps = {
  readonly runId: string;
  readonly findingsQueueHref: string;
  readonly diagramHref?: string | null;
  readonly sponsorSynopsisHref?: string | null;
  readonly manifestVersion?: string | null;
  readonly disabled?: boolean;
};

function buildMeetingPacketSteps(props: ReviewMeetingPacketButtonProps): readonly ReviewMeetingPacketStep[] {
  const runId = props.runId.trim();

  return [
    {
      id: "diagram",
      label: "Architecture diagram",
      description: "Open the review topology graph for screen-share or print.",
      href: props.diagramHref ?? resolveLibOpenReviewHref(runId, { hash: "architecture-graph" }),
    },
    {
      id: "findings",
      label: "Findings register",
      description: "Scoped findings queue for this review — triage open risks before the meeting.",
      href: props.findingsQueueHref,
    },
    {
      id: "decisions",
      label: "Decision record (DOCX)",
      description: "Consulting-style decision record export for CAB packets.",
      downloadLabel: "Download DOCX",
      exportFormat: "docx",
    },
    {
      id: "board-pack",
      label: "Review board package (PDF)",
      description: "Finalized review board PDF when the review is finalized.",
      downloadLabel: "Download PDF",
      exportFormat: "pdf",
    },
    {
      id: "sponsor-synopsis",
      label: "Sponsor briefing export",
      description: "Executive bottom-line summary for non-architect attendees.",
      href: props.sponsorSynopsisHref ?? resolveLibOpenReviewHref(runId, { hash: "sponsor-briefing" }),
    },
    {
      id: "meeting-capture",
      label: "Meeting capture (print)",
      description:
        "One-page room Q&A from presenter elicitation — print or save as PDF. Not a sealed record.",
      href: `${buildPackagePrintPath(runId)}#${PACKAGE_PRINT_MEETING_CAPTURE_SECTION_ID}`,
    },
  ];
}

export function buildReviewMeetingPacketSteps(
  props: ReviewMeetingPacketButtonProps,
): readonly ReviewMeetingPacketStep[] {
  return buildMeetingPacketSteps(props);
}

/** One-click CAB / meeting packet launcher with ordered exports and deep links. */
export function ReviewMeetingPacketButton(props: ReviewMeetingPacketButtonProps): ReactElement {
  const pathname = usePathname() ?? buildReviewWorkspaceRouteHref({ runId: props.runId });
  const searchParams = useSearchParams();
  const urlMeetingPacketOpen = parseReviewMeetingPacketOpenFromSearch(
    searchParams.get(REVIEW_MEETING_PACKET_OPEN_PARAM),
  );
  const [open, setOpenState] = useState(urlMeetingPacketOpen);
  const openRef = useRef(open);
  openRef.current = open;
  const [exportBusyStepId, setExportBusyStepId] = useState<string | null>(null);
  const steps = buildMeetingPacketSteps(props);
  const collateralExportBlockedReason = runCollateralSealedManifestCopyBlockedReason({
    runId: props.runId,
    manifestVersion: props.manifestVersion,
  });

  const syncMeetingPacketOpenToUrl = useCallback(
    (nextOpen: boolean) => {
      commitHrefIfChanged(
        reviewMeetingPacketPanelsHrefFromSearch(searchParams.toString(), nextOpen, pathname),
        { notify: false },
      );
    },
    [pathname, searchParams],
  );

  const setOpen = useCallback(
    (value: SetStateAction<boolean>) => {
      setOpenState((current) => {
        const next = typeof value === "function" ? value(current) : value;

        if (openRef.current === next) {
          return current;
        }

        openRef.current = next;
        syncMeetingPacketOpenToUrl(next);

        return next;
      });
    },
    [syncMeetingPacketOpenToUrl],
  );

  useEffect(() => {
    const syncOpenFromUrl = (): void => {
      const next = parseReviewMeetingPacketOpenFromSearch(
        new URLSearchParams(window.location.search).get(REVIEW_MEETING_PACKET_OPEN_PARAM),
      );

      if (openRef.current === next) {
        return;
      }

      openRef.current = next;
      setOpenState(next);
    };

    syncOpenFromUrl();
    window.addEventListener("popstate", syncOpenFromUrl);

    return () => {
      window.removeEventListener("popstate", syncOpenFromUrl);
    };
  }, []);

  useEffect(() => {
    if (openRef.current === urlMeetingPacketOpen) {
      return;
    }

    openRef.current = urlMeetingPacketOpen;
    setOpenState(urlMeetingPacketOpen);
  }, [urlMeetingPacketOpen]);

  const onDownloadStep = useCallback(
    (step: ReviewMeetingPacketStep) => {
      if (step.exportFormat === undefined || collateralExportBlockedReason !== null) {
        return;
      }

      setExportBusyStepId(step.id);

      void downloadRunPackageExport(props.runId, step.exportFormat)
        .catch((error: unknown) => {
          const failure = toApiLoadFailure(error);
          const blocked = runPackageExportMutationBlockedReason(failure);

          showError(step.downloadLabel ?? step.label, blocked ?? failure.message);
        })
        .finally(() => {
          setExportBusyStepId(null);
        });
    },
    [collateralExportBlockedReason, props.runId],
  );

  return (
    <Dialog open={open} onOpenChange={setOpen}>
      <DialogTrigger asChild>
        <Button
          type="button"
          variant="outline"
          size="sm"
          disabled={props.disabled === true}
          data-testid="review-meeting-packet-trigger"
        >
          Prepare meeting packet
        </Button>
      </DialogTrigger>
      <DialogContent className="max-w-lg">
        <DialogHeader>
          <DialogTitle>Prepare for review meeting</DialogTitle>
          <DialogDescription>
            Ordered packet for CAB or architecture review meetings: diagram, findings, decision record, and sponsor
            synopsis. Download or open each item in sequence.
          </DialogDescription>
        </DialogHeader>
        <ol className="m-0 list-decimal space-y-3 pl-5">
          {steps.map((step, index) => (
            <li key={step.id} className="space-y-1" data-testid={`review-meeting-packet-step-${step.id}`}>
              <p className={cn("m-0 font-medium text-al-text-primary", OPERATOR_TYPOGRAPHY.body)}>
                {index + 1}. {step.label}
              </p>
              <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>{step.description}</p>
              {step.href !== undefined || step.exportFormat !== undefined ? (
                <p className="m-0">
                  {step.downloadLabel !== undefined ? (
                    collateralExportBlockedReason !== null ? (
                      <span
                        className={cn("font-medium text-rose-700 dark:text-rose-300", OPERATOR_TYPOGRAPHY.helper)}
                        data-testid={`review-meeting-packet-export-${step.id}-blocked`}
                      >
                        {collateralExportBlockedReason}
                      </span>
                    ) : step.exportFormat !== undefined ? (
                      <button
                        type="button"
                        className={cn("font-medium underline underline-offset-2", OPERATOR_TYPOGRAPHY.helper)}
                        disabled={exportBusyStepId !== null}
                        data-testid={`review-meeting-packet-export-${step.id}`}
                        onClick={() => onDownloadStep(step)}
                      >
                        {exportBusyStepId === step.id ? "Downloading…" : step.downloadLabel}
                      </button>
                    ) : (
                      <a
                        className={cn("font-medium underline underline-offset-2", OPERATOR_TYPOGRAPHY.helper)}
                        href={step.href}
                      >
                        {step.downloadLabel}
                      </a>
                    )
                  ) : step.href !== undefined ? (
                    collateralExportBlockedReason !== null && step.id === "meeting-capture" ? (
                      <div className="space-y-1">
                        <span
                          className={cn("font-medium text-rose-700 dark:text-rose-300", OPERATOR_TYPOGRAPHY.helper)}
                          role="alert"
                          data-testid="review-meeting-packet-print-blocked"
                        >
                          {collateralExportBlockedReason}
                        </span>
                        {runCollateralExportBlockedBecauseUnsealed({
                          runId: props.runId,
                          manifestVersion: props.manifestVersion,
                        }) ? (
                          <RunDetailDeliverablesBlockedPrerequisiteLine
                            packageSealed={false}
                            testIdSuffix="meeting-packet-print"
                          />
                        ) : null}
                        <p
                          className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
                          data-testid="review-meeting-packet-print-finalize-not-load-failure"
                        >
                          {REVIEW_MEETING_PACKET_EXPORT_FINALIZE_NOT_LOAD_FAILURE_LINE}
                        </p>
                      </div>
                    ) : collateralExportBlockedReason !== null &&
                      runCollateralExportBlockedBecauseUnsealed({
                        runId: props.runId,
                        manifestVersion: props.manifestVersion,
                      }) &&
                      reviewMeetingPacketStepRequiresWorkingViewHonesty(step.id) ? (
                      <div className="space-y-1">
                        <a
                          className={cn("font-medium underline underline-offset-2", OPERATOR_TYPOGRAPHY.helper)}
                          href={step.href}
                          data-testid={`review-meeting-packet-working-view-${step.id}`}
                        >
                          Open working view →
                        </a>
                        <p
                          className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
                          data-testid={`review-meeting-packet-working-view-${step.id}-honesty`}
                        >
                          {REVIEW_MEETING_PACKET_WORKING_VIEW_NOT_PACKET_ARTIFACT_LINE}
                        </p>
                      </div>
                    ) : (
                      <a
                        className={cn("font-medium underline underline-offset-2", OPERATOR_TYPOGRAPHY.helper)}
                        href={step.href}
                      >
                        Open →
                      </a>
                    )
                  ) : null}
                </p>
              ) : null}
            </li>
          ))}
        </ol>
        {collateralExportBlockedReason !== null ? (
          <div className="space-y-1">
            {runCollateralExportBlockedBecauseUnsealed({
              runId: props.runId,
              manifestVersion: props.manifestVersion,
            }) ? (
              <>
                <RunDetailDeliverablesBlockedPrerequisiteLine
                  packageSealed={false}
                  testIdSuffix="meeting-packet-export"
                />
                <p
                  className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
                  data-testid="review-meeting-packet-export-finalize-not-load-failure"
                >
                  {REVIEW_MEETING_PACKET_EXPORT_FINALIZE_NOT_LOAD_FAILURE_LINE}
                </p>
              </>
            ) : null}
          </div>
        ) : null}
        <SponsorExportSendHonestyStrip className="w-full max-w-xl" testIdPrefix="review-meeting-packet-export" />
        <DialogFooter>
          <Button type="button" variant="secondary" onClick={() => setOpen(false)}>
            Close
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
