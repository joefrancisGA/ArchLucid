"use client";

import { useProductionEvalChrome } from "@/hooks/useProductionDeskChrome";

import { cn } from "@/lib/utils";
import Link from "next/link";

import { CopyIdButton } from "@/components/CopyIdButton";
import { OperatorPageHeader } from "@/components/operator/OperatorPageHeader";
import { buttonVariants } from "@/components/ui/button";
import { SeverityTag } from "@/components/ui/severity-tag";
import { StatusTag } from "@/components/ui/status-tag";
import { FavoriteReviewToggle } from "@/components/reviews/FavoriteReviewToggle";
import { ArchitectureObjectMapStrip } from "@/components/operator/ArchitectureObjectMapStrip";
import { ReviewAskDock } from "@/components/reviews/ReviewAskDock";
import { ReviewHeaderShareMenu } from "@/components/reviews/ReviewHeaderShareMenu";
import { ReviewPresenterHeaderButton } from "@/components/reviews/ReviewPresenterHeaderButton";
import { ReviewRoomHeaderButton } from "@/components/reviews/ReviewRoomHeaderButton";
import { ReviewRoomElicitationShortcutHost } from "@/components/reviews/ReviewRoomElicitationShortcutHost";
import { ReviewWorkspaceStaleBanner } from "@/components/reviews/ReviewWorkspaceStaleBanner";
import {
  PageContextualHelpButton,
  PAGE_HELP_SHORT_TRIGGER_TEXT,
} from "@/components/usability/PageContextualHelpButton";
import { WhyDisabledCtaHint } from "@/components/usability/WhyDisabledCtaHint";
import { SampleReviewDemoBanner } from "@/components/reviews/SampleReviewDemoBanner";
import {
  resolveReviewJourneyStep,
  ReviewJourneyStrip,
  ReviewObjectSentence,
} from "@/components/reviews/ReviewJourneyStrip";
import { ReviewWorkspaceLifecycleProgressStepper } from "@/components/reviews/ReviewWorkspaceLifecycleProgressStepper";
import { ReviewWorkspacePackageSearchScopeChip } from "@/components/reviews/ReviewWorkspacePackageSearchScopeChip";
import { ReviewWorkspaceDecisionVelocityNextStrip } from "@/components/reviews/ReviewWorkspaceDecisionVelocityNextStrip";
import { ReviewWorkspaceOpenGateReturnStrip } from "@/components/reviews/ReviewWorkspaceOpenGateReturnStrip";
import { ReviewWorkspaceUnifiedSearchHonestyStrip } from "@/components/reviews/ReviewWorkspaceUnifiedSearchHonestyStrip";
import { ReviewVocabularyRail } from "@/components/reviews/ReviewVocabularyRail";
import { resolveReviewWorkspaceLifecycle } from "@/lib/resolve-review-workspace-lifecycle";
import { usePathname, useSearchParams } from "next/navigation";
import { useCallback, useEffect, useRef, useState } from "react";

import { useReviewsListReturnNavHref } from "@/hooks/use-reviews-list-return-nav-href";
import { REVIEWS_LIST_PATH, architectureIdentityPath } from "@/lib/architecture/architecture-routes";
import { resolveWorkingFindingsInstrumentHref } from "@/lib/resolve-working-findings-instrument-href";
import { WorkingInstrumentDocumentTitle } from "@/components/architecture/WorkingInstrumentDocumentTitle";
import { useWorkspaceMode } from "@/components/WorkspaceModeProvider";
import { formatReviewGovernanceDecisionRecordedByDisplay } from "@/lib/run-detail-workspace-derive/review-metadata";
import { CTA_WIDTH, DESIGN_TOKENS, OPERATOR_LINK, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { clampReviewWorkspaceH1Title } from "@/lib/review-display-title";
import { REVIEW_WORKSPACE_CLAIM_DISCIPLINE } from "@/lib/review-workspace-evidence-copy";
import {
  deriveReviewRecordMetadataContext,
  isReviewPipelineIncomplete,
  resolveReviewMetadataAbsentReasons} from "@/lib/run-detail-workspace-derive";
import { formatWorkspacePrimaryConcernDisplay } from "@/lib/run-detail-workspace-derive/primary-concern-display";
import { whyDisabledReviewHeaderActions } from "@/lib/why-disabled-cta";
import type { RunDetailWorkspaceStatus } from "@/lib/run-detail-workspace-derive";
import {
  RUN_DETAIL_RECORD_METADATA_OPEN_PARAM,
  parseRunDetailRecordMetadataOpenFromSearch,
  runDetailRecordMetadataHrefFromSearch,
} from "@/lib/runs/run-detail-record-metadata-url";
import { commitHrefIfChanged } from "@/lib/navigation/replace-if-href-changed";

type ReviewMetadataField = {
  readonly key: string;
  readonly label: string;
  readonly value: string | null;
  readonly absentReason: string;
};

export type RunDetailWorkspaceHeaderProps = {
  readonly runId: string;
  readonly parentArchitectureId?: string | null;
  readonly h1Title: string;
  readonly eyebrowLabel: string;
  readonly reviewIdentifierLabel: string;
  readonly signedReviewRecordId: string | null;
  readonly signedReviewRecordIdLabel: string | null;
  readonly workspaceStatus: RunDetailWorkspaceStatus;
  readonly reviewOwner: string | null;
  readonly governanceDecisionRecordedByUserId?: string | null;
  readonly templateLabel: string | null;
  readonly finalizedAtLabel: string | null;
  readonly packageVersionLabel: string | null;
  readonly blockingApprovalCount?: number;
  readonly buyerPolishedArtifactTable?: boolean;
  readonly operatorGovernanceDecision?: string | null;
  readonly manifestStatus?: string | null;
};

function buildReviewMetadataFields(
  props: RunDetailWorkspaceHeaderProps,
  absentReasons: ReturnType<typeof resolveReviewMetadataAbsentReasons>,
): readonly ReviewMetadataField[] {
  return [
    {
      key: "governance-decision-recorded-by",
      label: "Approval decision recorded by",
      value: formatReviewGovernanceDecisionRecordedByDisplay(props.governanceDecisionRecordedByUserId),
      absentReason: absentReasons.governanceDecisionRecordedBy},
    {
      key: "review-template",
      label: "Review template",
      value: props.templateLabel,
      absentReason: absentReasons.reviewTemplate},
    {
      key: "finalized-at",
      label: "Finalized at",
      value: props.finalizedAtLabel,
      absentReason: absentReasons.finalizedAt},
    {
      key: "package-version",
      label: "Package version",
      value: props.packageVersionLabel,
      absentReason: absentReasons.packageVersion},
  ];
}

function buildCollapseMetadataFields(
  props: RunDetailWorkspaceHeaderProps,
  absentReasons: ReturnType<typeof resolveReviewMetadataAbsentReasons>,
): readonly ReviewMetadataField[] {
  const reviewId = props.runId.trim();

  return [
    {
      key: "review-id",
      label: "Review ID",
      value: reviewId.length > 0 ? reviewId : null,
      absentReason: "Review id was not stored."},
    ...buildReviewMetadataFields(props, absentReasons),
    {
      key: "signed-review-record-id",
      label: "Finalized review record ID",
      value: props.signedReviewRecordIdLabel,
      absentReason: absentReasons.signedReviewRecordId},
  ];
}

function renderMetadataField(
  field: ReviewMetadataField,
  signedReviewRecordId: string | null,
): React.JSX.Element {
  const copyableId =
    field.key === "review-id" && field.value !== null
      ? field.value
      : field.key === "signed-review-record-id" && signedReviewRecordId !== null
        ? signedReviewRecordId
        : null;

  return (
    <div key={field.key}>
      <dt className="font-medium text-neutral-500 dark:text-neutral-400">{field.label}</dt>
      <dd className="m-0 mt-1 text-neutral-800 dark:text-neutral-200">
        {field.value !== null ? (
          copyableId !== null ? (
            <span className="inline-flex min-w-0 flex-wrap items-center gap-x-2 gap-y-1">
              <code className={cn("break-all font-mono select-all", OPERATOR_TYPOGRAPHY.micro)}>
                {field.value}
              </code>
              <CopyIdButton
                value={copyableId}
                aria-label={field.key === "review-id" ? "Copy review ID" : "Copy finalized review record ID"}
              />
            </span>
          ) : (
            field.value
          )
        ) : (
          field.absentReason
        )}
      </dd>
    </div>
  );
}

function resolveMetadataDisclosureSummary(
  unrecordedFieldCount: number,
  metadataContext: ReturnType<typeof deriveReviewRecordMetadataContext>,
): string {
  if (metadataContext === "not-finalized") {
    return "Record metadata (pending finalization)";
  }

  return `Record metadata (${unrecordedFieldCount} fields not recorded)`;
}

function shouldShowReviewRecordMetadata(
  metadataContext: ReturnType<typeof deriveReviewRecordMetadataContext>,
  workspaceStatus: RunDetailWorkspaceStatus,
): boolean {
  if (metadataContext !== "not-finalized") {
    return true;
  }

  if (workspaceStatus.kind === "execution-failed") {
    return true;
  }

  return !isReviewPipelineIncomplete(workspaceStatus);
}

/** Customer-facing review header — title and review identity without repeating sponsor metrics. */
export function RunDetailWorkspaceHeader(props: RunDetailWorkspaceHeaderProps): React.JSX.Element {
  const pathname = usePathname() ?? "/";
  const searchParams = useSearchParams();
  const urlRecordMetadataOpen = parseRunDetailRecordMetadataOpenFromSearch(
    searchParams.get(RUN_DETAIL_RECORD_METADATA_OPEN_PARAM),
  );
  const { isWorkingMode } = useWorkspaceMode();
  const buyerPolishedShell = useProductionEvalChrome();
  const h1Title = clampReviewWorkspaceH1Title(props.h1Title);
  const parentArchitectureId = props.parentArchitectureId?.trim() ?? "";
  const reviewsListNavHref = useReviewsListReturnNavHref(REVIEWS_LIST_PATH);
  const navHref =
    isWorkingMode && parentArchitectureId.length > 0
      ? architectureIdentityPath(parentArchitectureId)
      : reviewsListNavHref;
  const findingsQueueHref = resolveWorkingFindingsInstrumentHref({
    architectureId: parentArchitectureId,
    runId: props.runId,
    filter: "all",
    isWorkingMode});
  const [recordMetadataOpen, setRecordMetadataOpenState] = useState(urlRecordMetadataOpen);
  const recordMetadataOpenRef = useRef(recordMetadataOpen);
  recordMetadataOpenRef.current = recordMetadataOpen;

  const syncRecordMetadataOpenToUrl = useCallback(
    (open: boolean) => {
      commitHrefIfChanged(
        runDetailRecordMetadataHrefFromSearch(searchParams.toString(), open, pathname),
        { notify: false },
      );
    },
    [pathname, searchParams],
  );

  const setRecordMetadataOpen = useCallback(
    (open: boolean) => {
      if (recordMetadataOpenRef.current === open) {
        return;
      }

      recordMetadataOpenRef.current = open;
      setRecordMetadataOpenState(open);
      syncRecordMetadataOpenToUrl(open);
    },
    [syncRecordMetadataOpenToUrl],
  );

  useEffect(() => {
    const syncRecordMetadataOpenFromUrl = (): void => {
      const nextOpen = parseRunDetailRecordMetadataOpenFromSearch(
        new URLSearchParams(window.location.search).get(RUN_DETAIL_RECORD_METADATA_OPEN_PARAM),
      );

      if (recordMetadataOpenRef.current === nextOpen) {
        return;
      }

      recordMetadataOpenRef.current = nextOpen;
      setRecordMetadataOpenState(nextOpen);
    };

    syncRecordMetadataOpenFromUrl();
    window.addEventListener("popstate", syncRecordMetadataOpenFromUrl);

    return () => {
      window.removeEventListener("popstate", syncRecordMetadataOpenFromUrl);
    };
  }, []);

  useEffect(() => {
    if (recordMetadataOpenRef.current === urlRecordMetadataOpen) {
      return;
    }

    recordMetadataOpenRef.current = urlRecordMetadataOpen;
    setRecordMetadataOpenState(urlRecordMetadataOpen);
  }, [urlRecordMetadataOpen]);

  const metadataContext = deriveReviewRecordMetadataContext(props.signedReviewRecordId);
  const absentReasons = resolveReviewMetadataAbsentReasons(metadataContext);
  const collapseMetadataFieldSet = buildCollapseMetadataFields(props, absentReasons);
  const unrecordedFieldCount = collapseMetadataFieldSet.filter((field) => field.value === null).length;
  const showReviewRecordMetadata = shouldShowReviewRecordMetadata(metadataContext, props.workspaceStatus);
  const reviewPipelineIncomplete = isReviewPipelineIncomplete(props.workspaceStatus);
  const reviewIsSealed =
    props.signedReviewRecordId !== null || props.workspaceStatus.kind === "finalized";
  const headerActionDisabledReason = whyDisabledReviewHeaderActions(props.workspaceStatus);
  const metadataDisclosureSummary = resolveMetadataDisclosureSummary(
    unrecordedFieldCount,
    metadataContext,
  );
  const headerActionsDisabledHintId = "review-header-actions-disabled-hint";

  return (
    <div data-testid="run-detail-workspace-header">
      <WorkingInstrumentDocumentTitle
        architectureDisplayName={h1Title}
        parentArchitectureId={parentArchitectureId}
      />
      <SampleReviewDemoBanner runId={props.runId} />
      <ReviewWorkspaceStaleBanner runId={props.runId} />
      <OperatorPageHeader
        navHref={navHref}
        title={h1Title}
        headingLevel="h1"
        subtitle={props.eyebrowLabel}
        claimDiscipline={buyerPolishedShell ? REVIEW_WORKSPACE_CLAIM_DISCIPLINE : undefined}
        claimDisciplineTestId="review-detail-claim-discipline"
        metadata={null}
        actions={
          <div className="flex min-w-0 flex-wrap items-start justify-end gap-2">
            {buyerPolishedShell ? null : (
              <PageContextualHelpButton triggerText={PAGE_HELP_SHORT_TRIGGER_TEXT} />
            )}
            <div
              className={cn(
                "flex min-w-0 flex-col items-end gap-1",
                reviewPipelineIncomplete ? "opacity-60" : undefined,
              )}
            >
              <ReviewHeaderShareMenu
                runId={props.runId}
                isCommitted={props.signedReviewRecordId !== null}
                manifestVersion={props.signedReviewRecordId}
                parentArchitectureId={props.parentArchitectureId}
                findingsQueueHref={findingsQueueHref}
                disabled={reviewPipelineIncomplete}
                disabledReason={headerActionDisabledReason}
                disabledDescribedById={
                  reviewPipelineIncomplete && headerActionDisabledReason !== null
                    ? headerActionsDisabledHintId
                    : undefined
                }
              />
            </div>
            <div
              className={cn(
                "flex min-w-0 flex-col items-end gap-1",
                reviewPipelineIncomplete ? "opacity-60" : undefined,
              )}
            >
              <ReviewAskDock
                runId={props.runId}
                reviewTitle={h1Title}
                disabled={reviewPipelineIncomplete}
                disabledReason={headerActionDisabledReason}
                disabledDescribedById={
                  reviewPipelineIncomplete && headerActionDisabledReason !== null
                    ? headerActionsDisabledHintId
                    : undefined
                }
              />
            </div>
            {reviewPipelineIncomplete && headerActionDisabledReason !== null ? (
              <WhyDisabledCtaHint
                id={headerActionsDisabledHintId}
                reason={headerActionDisabledReason}
                testId="review-header-actions-disabled-hint"
                className="max-w-[14rem] text-right"
              />
            ) : null}
            <ReviewRoomHeaderButton
              runId={props.runId}
              reviewCompleted={!reviewPipelineIncomplete}
              manifestVersion={props.signedReviewRecordId}
              parentArchitectureId={props.parentArchitectureId}
            />
            <ReviewPresenterHeaderButton
              runId={props.runId}
              reviewCompleted={!reviewPipelineIncomplete}
              manifestVersion={props.signedReviewRecordId}
              parentArchitectureId={props.parentArchitectureId}
            />
            <ReviewRoomElicitationShortcutHost />
            <FavoriteReviewToggle runId={props.runId} title={h1Title} size="sm" />
          </div>
        }
      >
        <ReviewObjectSentence isSealed={reviewIsSealed} />
        <ReviewJourneyStrip
          currentStep={resolveReviewJourneyStep(props.workspaceStatus)}
          isSealed={reviewIsSealed}
        />
        <ReviewWorkspaceLifecycleProgressStepper
          lifecycle={resolveReviewWorkspaceLifecycle({
            manifestId: props.signedReviewRecordId,
          })}
          reviewIsSealed={reviewIsSealed}
        />
        <ReviewWorkspacePackageSearchScopeChip />
        <ReviewWorkspaceUnifiedSearchHonestyStrip />
        <ReviewWorkspaceDecisionVelocityNextStrip
          runId={props.runId}
          signedReviewRecordId={props.signedReviewRecordId}
          workspaceStatusKind={props.workspaceStatus.kind}
          blockingApprovalCount={props.blockingApprovalCount ?? 0}
          buyerPolishedArtifactTable={props.buyerPolishedArtifactTable === true}
          operatorGovernanceDecision={props.operatorGovernanceDecision}
          manifestStatus={props.manifestStatus}
        />
        <ReviewWorkspaceOpenGateReturnStrip runId={props.runId} />
        <ReviewVocabularyRail />
        {!reviewPipelineIncomplete ? <ArchitectureObjectMapStrip focus="review" /> : null}
        <dl
          className={cn(
            "m-0 grid gap-3 sm:grid-cols-2 lg:grid-cols-3",
            OPERATOR_TYPOGRAPHY.body,
          )}
        >
          <div>
            <dt className="font-medium text-neutral-500 dark:text-neutral-400">Review status</dt>
            <dd className="m-0 mt-1">
              <StatusTag kind={props.workspaceStatus.statusTagKind} label={props.workspaceStatus.label} />
            </dd>
          </div>
          {showReviewRecordMetadata ? (
            <div className="sm:col-span-2 lg:col-span-3">
              <details
                className="rounded-lg border border-neutral-200 dark:border-neutral-800"
                data-testid="run-detail-record-metadata-disclosure"
                open={recordMetadataOpen}
                onToggle={(event) => {
                  event.preventDefault();
                  setRecordMetadataOpen(!recordMetadataOpenRef.current);
                }}
              >
                <summary className={cn("cursor-pointer px-4 py-2", OPERATOR_TYPOGRAPHY.cardTitle)}>
                  {metadataDisclosureSummary}
                </summary>
                <div className="grid gap-3 border-t border-neutral-200 px-4 py-3 dark:border-neutral-800 sm:grid-cols-2">
                  {collapseMetadataFieldSet.map((field) =>
                    renderMetadataField(field, props.signedReviewRecordId),
                  )}
                </div>
              </details>
            </div>
          ) : null}
        </dl>
      </OperatorPageHeader>
    </div>
  );
}

export type RunDetailWorkspaceSummaryStripProps = {
  readonly outcomeHeading: string;
  readonly reviewOutcome: string;
  readonly highestUnresolvedSeverity: string | null;
  readonly findingsSummaryLine: string;
  readonly evidenceCoverageLine: string;
  readonly primaryConcern: string | null;
  readonly materialSeverityLine?: string | null;
  /** When false, empty severity and primary concern cells use not-stored copy instead of None / no findings. */
  readonly hasFindingsSnapshot?: boolean;
  /** When set, metrics are hidden because the pipeline has not produced assessable outcomes yet. */
  readonly suppressedReason?: string | null;
  /** Highlights governance outcome when optimistic pass labels were withheld pending proof. */
  readonly governanceOutcomeEmphasizeAttention?: boolean;
};

/** Compact first-viewport review status summary near the title. */
export function RunDetailWorkspaceSummaryStrip(
  props: RunDetailWorkspaceSummaryStripProps,
): React.JSX.Element {
  const suppressedReason = props.suppressedReason?.trim() ?? "";
  const hasFindingsSnapshot = props.hasFindingsSnapshot !== false;
  const primaryConcernDisplay = formatWorkspacePrimaryConcernDisplay(
    props.primaryConcern,
    hasFindingsSnapshot,
  );
  const highestSeverityMissingCopy = "Highest unresolved severity was not stored.";
  const highestSeverityTrimmed = props.highestUnresolvedSeverity?.trim() ?? "";
  const highestSeverityIsExplicitNone = highestSeverityTrimmed.toLowerCase() === "none";

  return (
    <section
      id="review-summary"
      className="scroll-mt-24 rounded-lg border border-neutral-200 bg-al-surface-raised p-3 dark:border-neutral-800"
      data-testid="run-detail-workspace-summary"
      aria-label="Decision snapshot"
    >
      <h2 className={cn("m-0 mb-2 text-base font-semibold text-neutral-900 dark:text-neutral-100")}>
        Decision snapshot
      </h2>
      {suppressedReason.length > 0 ? (
        <p
          className={cn("m-0 text-neutral-700 dark:text-neutral-300", OPERATOR_TYPOGRAPHY.body)}
          data-testid="run-detail-workspace-summary-suppressed"
        >
          {suppressedReason}
        </p>
      ) : (
        <dl className={cn("m-0 grid gap-2 sm:grid-cols-2 lg:grid-cols-3", OPERATOR_TYPOGRAPHY.body)}>
        <div>
          <dt className="text-neutral-500 dark:text-neutral-400">{props.outcomeHeading}</dt>
          <dd
            className={cn(
              "m-0 mt-0.5 font-semibold",
              props.governanceOutcomeEmphasizeAttention === true
                ? "text-amber-900 dark:text-amber-100"
                : "text-neutral-900 dark:text-neutral-100",
            )}
            data-testid="run-detail-workspace-summary-governance-outcome"
          >
            {props.reviewOutcome}
          </dd>
        </div>
        <div>
          <dt className="text-neutral-500 dark:text-neutral-400">Highest unresolved severity</dt>
          <dd className="m-0 mt-0.5">
            {props.highestUnresolvedSeverity !== null && !highestSeverityIsExplicitNone ? (
              <SeverityTag severity={props.highestUnresolvedSeverity} />
            ) : (
              <span className="font-semibold text-neutral-900 dark:text-neutral-100">
                {hasFindingsSnapshot
                  ? highestSeverityIsExplicitNone
                    ? "No unresolved severity recorded."
                    : "No unresolved severity was stored."
                  : highestSeverityMissingCopy}
              </span>
            )}
          </dd>
        </div>
        <div>
          <dt className="text-neutral-500 dark:text-neutral-400">Evidence coverage</dt>
          <dd className="m-0 mt-0.5 font-semibold text-neutral-900 dark:text-neutral-100">
            {props.evidenceCoverageLine}
          </dd>
        </div>
        <div className="sm:col-span-2">
          <dt className="text-neutral-500 dark:text-neutral-400">Findings</dt>
          <dd className="m-0 mt-0.5 font-semibold text-neutral-900 dark:text-neutral-100">
            {props.findingsSummaryLine}
          </dd>
        </div>
        <div className="sm:col-span-2">
          <dt className="text-neutral-500 dark:text-neutral-400">Primary concern</dt>
          <dd className="m-0 mt-0.5 font-semibold text-neutral-900 dark:text-neutral-100">
            {primaryConcernDisplay}
          </dd>
        </div>
        {props.materialSeverityLine !== null && props.materialSeverityLine !== undefined ? (
          <div>
            <dt className="text-neutral-500 dark:text-neutral-400">Material severity (critical, error, warning)</dt>
            <dd className="m-0 mt-0.5 font-semibold tabular-nums text-neutral-900 dark:text-neutral-100">
              {props.materialSeverityLine}
              <span className="ml-1 font-normal text-neutral-500 dark:text-neutral-400">
                (subset of open findings above)
              </span>
            </dd>
          </div>
        ) : null}
      </dl>
      )}
    </section>
  );
}

export type RunDetailWorkspaceBlockingBannerProps = {
  readonly blockingCount: number;
};

export function RunDetailWorkspaceBlockingBanner(
  props: RunDetailWorkspaceBlockingBannerProps,
): React.JSX.Element | null {
  if (props.blockingCount <= 0) {
    return null;
  }

  const verb = props.blockingCount === 1 ? "blocks" : "block";
  const label = `${props.blockingCount} unresolved finding${props.blockingCount === 1 ? "" : "s"} currently ${verb} approval.`;

  return (
    <div
      className={cn(DESIGN_TOKENS.callout.blocked, "px-4 py-3")}
      data-testid="run-detail-blocking-approval-banner"
      role="status"
    >
      <p className={cn("m-0 font-medium text-al-text-primary", OPERATOR_TYPOGRAPHY.body)}>
        {label}
      </p>
    </div>
  );
}

export type RunDetailWorkspacePrimaryActionProps = {
  readonly label: string;
  readonly href: string | null;
  readonly commitBlockedReason: string | null;
};

export function RunDetailWorkspacePrimaryAction(
  props: RunDetailWorkspacePrimaryActionProps,
): React.JSX.Element {
  return (
    <div
      className="rounded-lg border border-neutral-200 bg-white p-4 dark:border-neutral-800 dark:bg-neutral-950"
      data-testid="run-detail-workspace-primary-action"
    >
      <p className={cn("m-0 mb-2 font-medium text-neutral-500 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.helper)}>
        Recommended next step
      </p>
      {props.commitBlockedReason !== null ? (
        <p className={cn("m-0 mb-2 text-amber-800 dark:text-amber-200", OPERATOR_TYPOGRAPHY.helper)}>
          {props.commitBlockedReason}
        </p>
      ) : null}
      {props.href !== null ? (
        <Link className={cn(buttonVariants({ variant: "default" }), CTA_WIDTH.content)} href={props.href}>
          {props.label}
        </Link>
      ) : (
        <button className={cn(buttonVariants({ variant: "default" }), CTA_WIDTH.content)} type="button">
          {props.label}
        </button>
      )}
    </div>
  );
}

export type RunDetailWorkspaceSeverityRailProps = {
  readonly criticalCount: number;
  readonly highCount: number;
  readonly mediumCount: number;
  readonly lowCount: number;
};

export function RunDetailWorkspaceSeverityRail(
  props: RunDetailWorkspaceSeverityRailProps,
): React.JSX.Element {
  return (
    <div
      className="rounded-lg border border-neutral-200 bg-white p-4 dark:border-neutral-800 dark:bg-neutral-950"
      data-testid="run-detail-severity-rail"
    >
      <p className={cn("m-0 mb-2 font-medium text-neutral-500 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.helper)}>
        Findings by severity
      </p>
      <ul className={cn("m-0 list-none space-y-1 p-0", OPERATOR_TYPOGRAPHY.body)}>
        <li className="flex justify-between gap-2">
          <span>Critical</span>
          <span className="font-semibold tabular-nums">{props.criticalCount}</span>
        </li>
        <li className="flex justify-between gap-2">
          <span>High</span>
          <span className="font-semibold tabular-nums">{props.highCount}</span>
        </li>
        <li className="flex justify-between gap-2">
          <span>Medium</span>
          <span className="font-semibold tabular-nums">{props.mediumCount}</span>
        </li>
        <li className="flex justify-between gap-2">
          <span>Low</span>
          <span className="font-semibold tabular-nums">{props.lowCount}</span>
        </li>
      </ul>
    </div>
  );
}
