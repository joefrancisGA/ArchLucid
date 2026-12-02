"use client";

import Link from "next/link";
import { usePathname, useSearchParams } from "next/navigation";
import { useMemo } from "react";

import { resolveDeskContinuityReviewOpenHref } from "@/lib/architecture/resolve-desk-continuity-review-href";

import { DocumentLayout } from "@/components/DocumentLayout";
import { IntegrationConnectChecklist } from "@/components/integrations/IntegrationConnectChecklist";
import { OperatorPageHeader } from "@/components/operator/OperatorPageHeader";
import { PackagePrintButton } from "@/components/reviews/PackagePrintButton";
import { RunDetailDeliverablesBlockedPrerequisiteLine } from "@/components/runs/RunDetailDeliverablesBlockedPrerequisiteLine";
import { StatusTag } from "@/components/ui/status-tag";
import { useProductionEvalChrome } from "@/hooks/useProductionDeskChrome";
import { useWorkingBackLocator } from "@/hooks/use-working-back-locator";
import { isBuyerPolishedOperatorShellEnv } from "@/lib/demo-ui-env";
import { OPERATOR_LAYOUT, OPERATOR_LINK, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { HELP_PAGE_LAYOUT } from "@/lib/help/help-page-layout";
import {
  resolvePackagePrintInspectEmphasizedStepId,
  resolvePackagePrintInspectSteps,
} from "@/lib/package-print-inspect-checklist";
import {
  PACKAGE_PRINT_FIRST_VIEWPORT_ID,
  PACKAGE_PRINT_PAGE_SUBTITLE_BUYER,
  PACKAGE_PRINT_PRIMARY_CONTENT_ID,
  PACKAGE_PRINT_SKIP_LINK_LABEL,
  PACKAGE_PRINT_SKIP_TARGET_ID,
} from "@/lib/package-print-page-copy";
import {
  PACKAGE_PRINT_MEETING_CAPTURE_HEADING,
  PACKAGE_PRINT_MEETING_CAPTURE_SECTION_ID,
  REVIEW_MEETING_CAPTURE_DISCLAIMER,
  hasReviewMeetingCapture,
  buildReviewMeetingCaptureMetaParts,
  formatReviewMeetingCaptureAnswer,
  formatReviewMeetingCaptureQuestionLabel,
} from "@/lib/reviews/review-meeting-capture-export";
import {
  PACKAGE_PRINT_BACK_LABEL,
  PACKAGE_PRINT_FINDINGS_HEADING,
  PACKAGE_PRINT_INSTRUCTIONS,
  PACKAGE_PRINT_META_CREATED_LABEL,
  formatPackagePrintCreatedMetadataLine,
  PACKAGE_PRINT_PAGE_TITLE,
  PACKAGE_PRINT_STATUS_HEADING,
  resolvePackagePrintSynopsisBody,
  resolvePackagePrintSynopsisHeading,
  resolvePackagePrintSemanticSupportBandDisplayLine,
  formatPackagePrintCoverageHonestyLine,
  PACKAGE_PRINT_SEMANTIC_SUPPORT_HEADING,
  buildPackagePrintPath,
  type PackagePrintPresentation,
} from "@/lib/package-print-view";
import { PACKAGE_PRINT_BODY_UNSEALED_NOT_SEALED_RECORD_LINE } from "@/lib/exports/package-print-body-unsealed-not-sealed-record-copy";
import { PACKAGE_PRINT_EXPORT_FINALIZE_NOT_LOAD_FAILURE_LINE } from "@/lib/exports/package-print-export-finalize-not-load-failure-copy";
import {
  runCollateralExportBlockedBecauseUnsealed,
} from "@/lib/runs/run-collateral-sealed-manifest-guard";
import { cn } from "@/lib/utils";

import { PackagePrintBreadcrumb } from "./PackagePrintBreadcrumb";
import { PackagePrintBuyerChrome } from "./PackagePrintBuyerChrome";
import { PackagePrintRehearsalHonestyStripView } from "./PackagePrintRehearsalHonestyStrip";
import { PackagePrintNextReviewFooterClient } from "./PackagePrintNextReviewFooterClient";
import { PackagePrintTransparencyTrailSection } from "./PackagePrintTransparencyTrailSection";
import { ActorDependentFindingsQuietEnginesHint } from "@/components/findings/ActorDependentFindingsQuietEnginesHint";

export type PackagePrintPageViewProps = {
  readonly presentation: PackagePrintPresentation;
  readonly listScopedRunId?: string | null;
  readonly parentArchitectureId?: string | null;

  readonly meetingCaptureBlockedReason?: string | null;
};

/** Print-friendly architecture package summary (TB-2205). */
export function PackagePrintPageView(props: PackagePrintPageViewProps): React.JSX.Element {
  const { presentation, listScopedRunId = null, meetingCaptureBlockedReason = null } = props;
  const pathname = usePathname() ?? "";
  const searchParams = useSearchParams();
  const { reviewJobHref: backHref } = useWorkingBackLocator({
    reviewId: presentation.runId,
    reviewTab: "review-package",
    architectureId: props.parentArchitectureId,
  });

  const buyerPolishedShell = useProductionEvalChrome();
  const scopedListRunId = (listScopedRunId ?? "").trim();
  const listScopedRunFilterActive = scopedListRunId.length > 0;
  const scopedListRunOpenHref = useMemo(
    () =>
      resolveDeskContinuityReviewOpenHref(scopedListRunId, {
        pathname,
        search: searchParams.toString(),
        architectureId: props.parentArchitectureId,
      }),
    [pathname, props.parentArchitectureId, scopedListRunId, searchParams],
  );
  const packagePrintInspectSteps = resolvePackagePrintInspectSteps({
    reviewPicked: presentation.runId.trim().length > 0,
    summaryLoaded: true,
    printReady: true,
  });
  const packagePrintInspectEmphasizedStepId = resolvePackagePrintInspectEmphasizedStepId({
    reviewPicked: presentation.runId.trim().length > 0,
    summaryLoaded: true,
    printReady: true,
  });
  const packagePrintClearScopeHref = buildPackagePrintPath(presentation.runId);
  const meetingCaptureEntries = presentation.meetingCaptureEntries ?? [];
  const showMeetingCapture = hasReviewMeetingCapture(meetingCaptureEntries);
  const packagePrintUnsealed = runCollateralExportBlockedBecauseUnsealed({
    runId: presentation.runId,
    manifestVersion: presentation.manifestVersionForGuard,
  });

  const packagePrintBodyUnsealedHonesty =
    packagePrintUnsealed ? (
      <section className="space-y-1" data-testid="package-print-body-unsealed-honesty">
        <RunDetailDeliverablesBlockedPrerequisiteLine packageSealed={false} testIdSuffix="package-print-body" />
        <p
          className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
          data-testid="package-print-body-finalize-not-load-failure"
        >
          {PACKAGE_PRINT_EXPORT_FINALIZE_NOT_LOAD_FAILURE_LINE}
        </p>
        <p
          className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
          data-testid="package-print-body-not-sealed-record"
        >
          {PACKAGE_PRINT_BODY_UNSEALED_NOT_SEALED_RECORD_LINE}
        </p>
      </section>
    ) : null;

  const packagePrintMeetingCaptureBlockedSection =
    !showMeetingCapture && meetingCaptureBlockedReason !== null ? (
      <section
        className="space-y-2"
        data-testid="package-print-meeting-capture-blocked"
      >
        <h2 className={cn("m-0", OPERATOR_TYPOGRAPHY.cardTitle)}>{PACKAGE_PRINT_MEETING_CAPTURE_HEADING}</h2>
        <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)} role="alert">
          {meetingCaptureBlockedReason}
        </p>
      </section>
    ) : null;

  const packagePrintPageHeader = (
    <OperatorPageHeader
      title={presentation.title}
      titleTestId="package-print-title"
      headingLevel="h1"
      breadcrumb={
        buyerPolishedShell ? (
          <PackagePrintBreadcrumb
            runId={presentation.runId}
            reviewTitle={presentation.title}
            backHref={backHref}
          />
        ) : (
          <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
            {PACKAGE_PRINT_PAGE_TITLE}
          </p>
        )
      }
      subtitle={
        buyerPolishedShell ? <p className="m-0">{PACKAGE_PRINT_PAGE_SUBTITLE_BUYER}</p> : undefined
      }
      subtitleClassName="max-w-3xl leading-relaxed"
      metadata={
        <span className={cn("text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
          {PACKAGE_PRINT_META_CREATED_LABEL}: {formatPackagePrintCreatedMetadataLine(presentation.createdUtc)}
        </span>
      }
    />
  );

  const packagePrintWorkspaceBody = (
    <>
      {presentation.rehearsalHonestyStrip !== null && presentation.rehearsalHonestyStrip !== undefined ? (
        <PackagePrintRehearsalHonestyStripView strip={presentation.rehearsalHonestyStrip} />
      ) : null}

      {packagePrintBodyUnsealedHonesty}

      <section className="space-y-2" aria-labelledby="package-print-status-heading">
        <h2 id="package-print-status-heading" className={cn("m-0", OPERATOR_TYPOGRAPHY.cardTitle)}>
          {PACKAGE_PRINT_STATUS_HEADING}
        </h2>
        <StatusTag
          kind={presentation.statusKind}
          label={presentation.statusLabel}
          data-testid="package-print-status"
        />
      </section>

      <section className="space-y-2" aria-labelledby="package-print-findings-heading">
        <h2 id="package-print-findings-heading" className={cn("m-0", OPERATOR_TYPOGRAPHY.cardTitle)}>
          {PACKAGE_PRINT_FINDINGS_HEADING}
        </h2>
        <p
          className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.body)}
          data-testid="package-print-findings-summary"
        >
          {presentation.findingsSummary}
        </p>
      </section>

      <section className="space-y-2" aria-labelledby="package-print-synopsis-heading">
        <h2 id="package-print-synopsis-heading" className={cn("m-0", OPERATOR_TYPOGRAPHY.cardTitle)}>
          {resolvePackagePrintSynopsisHeading(presentation.statusLabel)}
        </h2>
        <p
          className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.body)}
          data-testid="package-print-sponsor-synopsis"
        >
          {resolvePackagePrintSynopsisBody(presentation)}
        </p>
      </section>

      <section className="space-y-2" aria-labelledby="package-print-semantic-support-heading">
        <h2
          id="package-print-semantic-support-heading"
          className={cn("m-0", OPERATOR_TYPOGRAPHY.cardTitle)}
        >
          {PACKAGE_PRINT_SEMANTIC_SUPPORT_HEADING}
        </h2>
        <p
          className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.body)}
          data-testid="package-print-semantic-support-band-line"
        >
          {resolvePackagePrintSemanticSupportBandDisplayLine(presentation.semanticSupportBandStampLine, {
            findingsSnapshotPresent: presentation.semanticSupportFindingsSnapshotPresent,
            decisionGradeCount: presentation.semanticSupportDecisionGradeCount,
          })}
        </p>
      </section>

      {showMeetingCapture ? (
        <section
          id={PACKAGE_PRINT_MEETING_CAPTURE_SECTION_ID}
          className="space-y-2"
          aria-labelledby="package-print-meeting-capture-heading"
          data-testid="package-print-meeting-capture"
        >
          <h2 id="package-print-meeting-capture-heading" className={cn("m-0", OPERATOR_TYPOGRAPHY.cardTitle)}>
            {PACKAGE_PRINT_MEETING_CAPTURE_HEADING}
          </h2>
          <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
            {REVIEW_MEETING_CAPTURE_DISCLAIMER}
          </p>
          {packagePrintUnsealed ? (
            <RunDetailDeliverablesBlockedPrerequisiteLine
              packageSealed={false}
              testIdSuffix="package-print-meeting-capture"
            />
          ) : null}
          <ol className="m-0 list-decimal space-y-3 pl-5">
            {meetingCaptureEntries.map((entry) => {
              const meetingCaptureMeta = buildReviewMeetingCaptureMetaParts(entry);

              return (
              <li key={`${entry.questionLabel}:${entry.answer}`} className="space-y-1">
                <p className={cn("m-0 font-medium text-al-text-primary", OPERATOR_TYPOGRAPHY.body)}>
                  {formatReviewMeetingCaptureQuestionLabel(entry.questionLabel)}
                </p>
                <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.body)}>
                  {formatReviewMeetingCaptureAnswer(entry.answer)}
                </p>
                {meetingCaptureMeta.length > 0 ? (
                  <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
                    {meetingCaptureMeta.join(" · ")}
                  </p>
                ) : null}
              </li>
              );
            })}
          </ol>
        </section>
      ) : null}

      {presentation.transparencyTrail !== undefined ? (
        <PackagePrintTransparencyTrailSection trail={presentation.transparencyTrail ?? null} />
      ) : null}

      {presentation.showQuietEnginesHint === true ? (
        <div data-testid="package-print-quiet-engines-hint">
          <ActorDependentFindingsQuietEnginesHint
            show
            hintKind={presentation.quietEnginesHintKind ?? "quiet-engines"}
            workingMode
            runId={presentation.runId}
          />
        </div>
      ) : null}

      {!buyerPolishedShell ? (
        <p
          className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.body)}
          data-testid="package-print-coverage-honesty"
        >
          {formatPackagePrintCoverageHonestyLine(presentation.coverageHonestyLine)}
        </p>
      ) : (
        <p
          className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.body)}
          data-testid="package-print-coverage-honesty"
        >
          {formatPackagePrintCoverageHonestyLine(presentation.coverageHonestyLine)}
        </p>
      )}
    </>
  );

  return (
    <div
      className="w-full max-w-3xl space-y-4 p-4 print:max-w-none print:p-0"
      data-testid="package-print-page"
    >
      <div
        className="flex flex-wrap items-center justify-between gap-2 print:hidden"
        data-testid="package-print-actions"
      >
        <Link href={backHref} className={OPERATOR_LINK.inline} data-testid="package-print-back">
          {PACKAGE_PRINT_BACK_LABEL}
        </Link>
        <PackagePrintButton
          runId={presentation.runId}
          manifestVersion={presentation.manifestVersionForGuard}
        />
      </div>

      {!buyerPolishedShell ? (
        <p
          className={cn("m-0 text-al-text-secondary print:hidden", OPERATOR_TYPOGRAPHY.helper)}
          data-testid="package-print-instructions"
        >
          {PACKAGE_PRINT_INSTRUCTIONS}
        </p>
      ) : null}

      {listScopedRunFilterActive ? (
        <p
          className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.body)}
          data-testid="package-print-run-scope-banner"
        >
          <span className="print:hidden">
            {"Print view scoped to findings queue for review "}
            <span className="font-mono text-al-text-primary">{scopedListRunId}</span>
            {" · "}
            <Link className={OPERATOR_LINK.inline} href={packagePrintClearScopeHref}>
              Clear review scope
            </Link>
            {" · "}
            <Link
              className={OPERATOR_LINK.inline}
              href={scopedListRunOpenHref}
            >
              Open review
            </Link>
          </span>
          <span className="hidden print:inline">
            {`Print view scoped to findings queue for review ${scopedListRunId}. This PDF is not the full sealed architecture package.`}
          </span>
        </p>
      ) : null}

      {!buyerPolishedShell ? (
        <div className="print:hidden">
          <IntegrationConnectChecklist
            title="Package print checklist"
            steps={packagePrintInspectSteps}
            emphasizedStepId={packagePrintInspectEmphasizedStepId}
            testIdPrefix="package-print"
          />
        </div>
      ) : null}

      <DocumentLayout>
        {buyerPolishedShell ? (
          <>
            <a href={`#${PACKAGE_PRINT_SKIP_TARGET_ID}`} className={HELP_PAGE_LAYOUT.technicalReferenceSkipLink}>
              {PACKAGE_PRINT_SKIP_LINK_LABEL}
            </a>

            <div
              id={PACKAGE_PRINT_PRIMARY_CONTENT_ID}
              data-testid={PACKAGE_PRINT_PRIMARY_CONTENT_ID}
              className={cn("scroll-mt-24", OPERATOR_LAYOUT.sectionStack)}
            >
              <div data-testid="package-print-workspace-header">{packagePrintPageHeader}</div>

              <div
                id={PACKAGE_PRINT_FIRST_VIEWPORT_ID}
                data-testid={PACKAGE_PRINT_FIRST_VIEWPORT_ID}
                className={cn(
                  "scroll-mt-24 border-b border-neutral-200 pb-6 dark:border-neutral-800",
                  OPERATOR_LAYOUT.sectionStack,
                )}
              >
                <PackagePrintBuyerChrome runId={presentation.runId} />
                {packagePrintWorkspaceBody}
                {packagePrintMeetingCaptureBlockedSection}
              </div>

              <div className="print:hidden">
                <IntegrationConnectChecklist
                  title="Package print checklist"
                  steps={packagePrintInspectSteps}
                  emphasizedStepId={packagePrintInspectEmphasizedStepId}
                  testIdPrefix="package-print"
                />
              </div>
            </div>
          </>
        ) : (
          <>
            {packagePrintPageHeader}
            <PackagePrintBuyerChrome runId={presentation.runId} />
            {packagePrintWorkspaceBody}
            {packagePrintMeetingCaptureBlockedSection}
          </>
        )}
      </DocumentLayout>

      <PackagePrintNextReviewFooterClient runId={presentation.runId} />
    </div>
  );
}
