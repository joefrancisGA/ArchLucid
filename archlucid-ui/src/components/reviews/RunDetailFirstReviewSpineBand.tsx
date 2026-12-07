"use client";

import Link from "next/link";
import type { ReactElement } from "react";
import { useEffect, useMemo } from "react";

import { useOperatorScopeQueryKey } from "@/hooks/use-operator-scope-query-key";
import { resolveLibReviewProvenanceHref } from "@/lib/architecture/lib-open-review-href";
import { writeArchLucidOpenGateReturnRecord } from "@/lib/architecture/archlucid-open-gate-return-storage";

import { ReviewCognitiveLoadGuidance } from "@/components/reviews/ReviewCognitiveLoadGuidance";
import { ReviewWorkspaceDeferredNotificationsDrawer } from "@/components/reviews/ReviewWorkspaceDeferredNotificationsDrawer";
import type { ReviewWorkspaceDeferredNotificationLine } from "@/components/reviews/ReviewWorkspaceDeferredNotificationsDrawer";
import { Button } from "@/components/ui/button";
import { StatusTag } from "@/components/ui/status-tag";
import { PolicyPackInfluenceHonestyChip } from "@/components/reviews/PolicyPackInfluenceHonestyChip";
import { OPERATOR_LINK, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { CORE_PILOT_SPINE_CLEAR_NEXT_ACTION } from "@/lib/core-pilot-first-review-copy";
import { POLICY_PACK_DELTA_DEMO_HELP_PATH } from "@/lib/policy/policy-pack-delta-demo-help-route";
import {
  FIRST_REVIEW_SPINE_CLASSIFICATION_COUNTS_NOT_STORED,
  FIRST_REVIEW_SPINE_DISPOSITIONS_NOT_STORED,
  FIRST_REVIEW_SPINE_OPEN_GATE_NOT_STORED,
  FIRST_REVIEW_SPINE_NO_OPEN_GATE_CLEAR_LINE,
  FIRST_REVIEW_SPINE_NO_OPEN_GATE_EVIDENCE_REF_NOT_STORED,
  isFirstReviewOpenGateLabel,
  resolveFirstReviewSpineOpenGateSectionId,
  resolveFirstReviewOpenGateReviewHref,
  resolveFirstReviewFindingsWorkspaceHref,
  resolveFirstReviewRecordDispositionHref,
  resolveFirstReviewTopFindingInspectHref,
  type FirstReviewSpineBandSummary,
} from "@/lib/reviews/first-review-spine-band";
import type { QuickDecisionFinding } from "@/lib/quick-decision-finding-from-detail";
import { SEMANTIC_SUPPORT_BAND_ASYNC_MAY_LAG_COPY } from "@/lib/semantic-support-band-async-honesty";
import { buildReviewDetailTabHref } from "@/lib/review-detail-workspace-tabs";
import {
  resolveReviewCognitiveLoadEmptyLine,
  resolveReviewCognitiveLoadNextAction,
  resolveReviewCognitiveLoadPrimaryAction,
} from "@/lib/reviews/review-cognitive-load-copy";
import { cn } from "@/lib/utils";

export type RunDetailFirstReviewSpineBandProps = {
  readonly summary: FirstReviewSpineBandSummary;
  readonly className?: string;
  readonly unmappedFindingCount?: number;
  readonly runId?: string | null;
  /** When set, open-gate and findings links use the Working nested review desk (ADR 0077). */
  readonly architectureId?: string | null;
  readonly isSample?: boolean | null;
  readonly manifestVersion?: string | null;
  readonly sampleSponsorParagraph?: string | null;
  /** Tab cognitive strip owns the open-gate primary on the tabbed workspace — hide duplicate spine CTAs. */
  readonly suppressOpenGatePrimaryForTabCognitiveStrip?: boolean;
  readonly openGateNavigationInput?: {
    readonly findings: readonly QuickDecisionFinding[];
    readonly hasFindingsSnapshot: boolean;
    readonly reviewHasGoldenManifest: boolean;
  } | null;
};

function gateOutcomeStatusKind(
  tone: FirstReviewSpineBandSummary["gateOutcomeTone"],
): "approved" | "needs-attention" | "blocked" {
  if (tone === "success") {
    return "approved";
  }

  if (tone === "danger") {
    return "blocked";
  }

  return "needs-attention";
}

/** Unified first-viewport spine: gate outcome, execution mode, classification counts, top finding. */
export function RunDetailFirstReviewSpineBand(props: RunDetailFirstReviewSpineBandProps): ReactElement {
  const { summary } = props;
  const scope = useOperatorScopeQueryKey();
  const openGateSectionId = resolveFirstReviewSpineOpenGateSectionId(summary.openGateReviewTab);
  const trimmedRunId = props.runId?.trim() ?? "";
  const hasOpenGateNavigationInput =
    props.openGateNavigationInput !== null && props.openGateNavigationInput !== undefined;

  const openGateHref = useMemo((): string | null => {
    if (summary.openGateReviewTab === null || trimmedRunId.length === 0) {
      return null;
    }

    if (!hasOpenGateNavigationInput) {
      return null;
    }

    return resolveFirstReviewOpenGateReviewHref({
      runId: trimmedRunId,
      findings: props.openGateNavigationInput.findings,
      hasFindingsSnapshot: props.openGateNavigationInput.hasFindingsSnapshot,
      reviewHasGoldenManifest: props.openGateNavigationInput.reviewHasGoldenManifest,
      architectureId: props.architectureId,
    });
  }, [hasOpenGateNavigationInput, props.architectureId, props.openGateNavigationInput, summary.openGateReviewTab, trimmedRunId]);

  const findingsWorkspaceHref = useMemo((): string | null => {
    if (trimmedRunId.length === 0 || !hasOpenGateNavigationInput) {
      return null;
    }

    return resolveFirstReviewFindingsWorkspaceHref({
      runId: trimmedRunId,
      findings: props.openGateNavigationInput.findings,
      hasFindingsSnapshot: props.openGateNavigationInput.hasFindingsSnapshot,
      architectureId: props.architectureId,
    });
  }, [hasOpenGateNavigationInput, props.architectureId, props.openGateNavigationInput, trimmedRunId]);

  const topFindingInspectHref = useMemo((): string | null => {
    if (trimmedRunId.length === 0 || !hasOpenGateNavigationInput) {
      return null;
    }

    return resolveFirstReviewTopFindingInspectHref({
      runId: trimmedRunId,
      topFindingId: summary.topFindingId,
      hasFindingsSnapshot: props.openGateNavigationInput.hasFindingsSnapshot,
      architectureId: props.architectureId,
    });
  }, [hasOpenGateNavigationInput, props.architectureId, props.openGateNavigationInput, summary.topFindingId, trimmedRunId]);

  const recordDispositionHref = useMemo((): string | null => {
    if (trimmedRunId.length === 0 || !hasOpenGateNavigationInput) {
      return null;
    }

    return resolveFirstReviewRecordDispositionHref({
      runId: trimmedRunId,
      findings: props.openGateNavigationInput.findings,
      hasFindingsSnapshot: props.openGateNavigationInput.hasFindingsSnapshot,
      architectureId: props.architectureId,
    });
  }, [hasOpenGateNavigationInput, props.architectureId, props.openGateNavigationInput, trimmedRunId]);

  const openGateLinkEnabled =
    openGateHref !== null
    && hasOpenGateNavigationInput
    && props.openGateNavigationInput?.hasFindingsSnapshot !== false;
  const trimmedManifestVersion = props.manifestVersion?.trim() ?? "";
  const cognitiveNextAction = resolveReviewCognitiveLoadNextAction({
    openGateReviewTab: summary.openGateReviewTab,
    openGateLabel: summary.openGateLabel,
    evidenceReferenceCountNotStored: summary.evidenceReferenceCountNotStored,
  });
  const cognitiveEmptyLine = resolveReviewCognitiveLoadEmptyLine({
    openGateReviewTab: summary.openGateReviewTab,
    openGateLabel: summary.openGateLabel,
    evidenceReferenceCountNotStored: summary.evidenceReferenceCountNotStored,
  });
  const sponsorPacketHref =
    summary.openGateLabel === null
    && !summary.evidenceReferenceCountNotStored
    && trimmedRunId.length > 0
      ? buildReviewDetailTabHref(trimmedRunId, "review-package", { architectureId: props.architectureId })
      : null;

  useEffect(() => {
    const trimmedRunId = props.runId?.trim() ?? "";

    if (
      !openGateLinkEnabled
      || openGateHref === null
      || summary.openGateLabel === null
      || !isFirstReviewOpenGateLabel(summary.openGateLabel)
      || trimmedRunId.length === 0
      || scope.workspaceId.trim().length === 0
    ) {
      return;
    }

    const trimmedTopFindingId = summary.topFindingId?.trim() ?? "";

    writeArchLucidOpenGateReturnRecord(scope.workspaceId, {
      runId: trimmedRunId,
      openGateLabel: summary.openGateLabel,
      href: openGateHref,
      recordedAtUtc: new Date().toISOString(),
      findingId: trimmedTopFindingId.length > 0 ? trimmedTopFindingId : null,
    });
  }, [
    openGateHref,
    openGateLinkEnabled,
    props.runId,
    scope.workspaceId,
    summary.openGateLabel,
    summary.topFindingId,
  ]);


  const cognitivePrimaryAction =
    openGateLinkEnabled && openGateHref !== null
      ? null
      : resolveReviewCognitiveLoadPrimaryAction({
          openGateReviewTab: summary.openGateReviewTab,
          openGateLabel: summary.openGateLabel,
          evidenceReferenceCountNotStored: summary.evidenceReferenceCountNotStored,
          openGateHref,
          sponsorPacketHref,
        });
  const deferredNotificationLines = useMemo((): ReviewWorkspaceDeferredNotificationLine[] => {
    const lines: ReviewWorkspaceDeferredNotificationLine[] = [];

    if (summary.gateOutcomeDetail !== null) {
      lines.push({ id: "gate-outcome-detail", text: summary.gateOutcomeDetail });
    }

    if (props.isSample !== true && props.manifestVersion !== undefined) {
      const versionLine = trimmedManifestVersion.length > 0 ? trimmedManifestVersion : "Version was not stored.";
      lines.push({ id: "review-snapshot-version", text: `Review snapshot: ${versionLine}` });
    }

    if (summary.semanticSupportLine !== null) {
      lines.push({ id: "semantic-support-line", text: summary.semanticSupportLine });
    }

    if (summary.showLaneBHonesty) {
      lines.push({ id: "lane-b-honesty", text: SEMANTIC_SUPPORT_BAND_ASYNC_MAY_LAG_COPY });
    }

    return lines;
  }, [props.isSample, props.manifestVersion, summary.gateOutcomeDetail, summary.semanticSupportLine, summary.showLaneBHonesty, trimmedManifestVersion]);
  const openGateLinkAriaLabel = ((): string | undefined => {
    if (!openGateLinkEnabled || summary.openGateReviewTab === null) {
      return undefined;
    }

    const trimmedLabel = summary.openGateLabel?.trim() ?? "";

    if (trimmedLabel.length > 0) {
      return `Open the gate: ${trimmedLabel} (${summary.openGateReviewTab} tab)`;
    }

    return `Open the gate (${summary.openGateReviewTab} tab)`;
  })();

  return (
    <section
      id={openGateSectionId ?? undefined}
      className={cn(
        "scroll-mt-24 rounded-md border border-neutral-200 bg-al-surface-raised px-3 py-3 dark:border-neutral-800",
        props.className,
      )}
      data-testid="run-detail-first-review-spine-band"
      aria-label="First-review spine"
    >
      {(["findings", "review-package"] as const)
        .filter((tab) => tab !== summary.openGateReviewTab)
        .map((tab) => (
          <span
            key={tab}
            id={resolveFirstReviewSpineOpenGateSectionId(tab) ?? undefined}
            className="block scroll-mt-24"
          />
        ))}
      <div className="flex flex-wrap items-center gap-2">
        <p className={cn("m-0 font-semibold text-al-text-primary", OPERATOR_TYPOGRAPHY.body)}>First-review spine</p>
        <StatusTag
          kind={gateOutcomeStatusKind(summary.gateOutcomeTone)}
          label={`Gate: ${summary.gateOutcomeLabel}`}
          data-testid="run-detail-first-review-spine-gate"
        />
        {summary.executionModeLabel !== null ? (
          <StatusTag
            kind="neutral"
            label={
              summary.executionModeLabel === "Execution mode was not stored"
                ? summary.executionModeLabel
                : `${summary.executionModeLabel} execution`
            }
            data-testid="run-detail-first-review-spine-execution-mode"
          />
        ) : null}
      </div>

      <ReviewCognitiveLoadGuidance
        nextAction={cognitiveNextAction}
        emptyLine={cognitiveEmptyLine}
        primaryAction={cognitivePrimaryAction}
      />

      <ReviewWorkspaceDeferredNotificationsDrawer lines={deferredNotificationLines} />

      <p className={cn("m-0 mt-2 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)} data-testid="review-open-gate">
        {summary.openGateLabel === FIRST_REVIEW_SPINE_OPEN_GATE_NOT_STORED ? (
          FIRST_REVIEW_SPINE_OPEN_GATE_NOT_STORED
        ) : summary.openGateLabel === null ? (
          summary.evidenceReferenceCountNotStored
            ? FIRST_REVIEW_SPINE_NO_OPEN_GATE_EVIDENCE_REF_NOT_STORED
            : `${FIRST_REVIEW_SPINE_NO_OPEN_GATE_CLEAR_LINE} ${CORE_PILOT_SPINE_CLEAR_NEXT_ACTION}`
        ) : (
          <>
            Open gate: {summary.openGateLabel}.{" "}
            {props.runId !== null && props.runId !== undefined && props.runId.trim().length > 0 ? (
              openGateLinkEnabled ? (
                `Next action: ${summary.openGateNextAction ?? "Use the button below to open the gate."}`
              ) : hasOpenGateNavigationInput && props.openGateNavigationInput?.hasFindingsSnapshot === false ? (
                "Findings snapshot was not stored — open gate link withheld."
              ) : (
                "Open gate link withheld until review context is available."
              )
            ) : (
              "Review id was not stored."
            )}
          </>
        )}
      </p>

      {openGateLinkEnabled && openGateHref !== null && (
        props.suppressOpenGatePrimaryForTabCognitiveStrip !== true
        || (summary.showDispositionNextAction && recordDispositionHref !== null)
      ) ? (
        <div className="mt-2 flex flex-wrap gap-2">
          {props.suppressOpenGatePrimaryForTabCognitiveStrip !== true ? (
            <Button asChild size="sm" data-testid="run-detail-first-review-spine-open-gate-primary">
              <Link href={openGateHref} aria-label={openGateLinkAriaLabel}>
                {summary.openGateLabel !== null && summary.openGateLabel.trim().length > 0
                  ? `Open gate: ${summary.openGateLabel}`
                  : "Open the gate"}
              </Link>
            </Button>
          ) : null}
          {summary.showDispositionNextAction && recordDispositionHref !== null ? (
            <Link
              href={recordDispositionHref}
              className={OPERATOR_LINK.inline}
              data-testid="run-detail-first-review-spine-record-disposition-primary"
            >
              Record disposition
            </Link>
          ) : null}
        </div>
      ) : null}

      {summary.showTopFindingRow ? (
        <p className={cn("m-0 mt-2 text-al-text-primary", OPERATOR_TYPOGRAPHY.body)} data-testid="run-detail-first-review-spine-top-finding">
          <span className="font-semibold">
            {summary.topFindingRankLabel ?? "Decision-grade finding:"}
          </span>{" "}
          {summary.topFindingSeverityLabel !== null
          && !summary.topFindingSeverityLabel.startsWith("Severity")
            ? `[${summary.topFindingSeverityLabel}] `
            : summary.topFindingSeverityLabel !== null
              ? `${summary.topFindingSeverityLabel} `
              : ""}
          {topFindingInspectHref !== null ? (
            <Link
              href={topFindingInspectHref}
              className={OPERATOR_LINK.inline}
              data-testid="run-detail-first-review-spine-top-finding-link"
            >
              {summary.topFindingTitle}
            </Link>
          ) : (
            summary.topFindingTitle
          )}
        </p>
      ) : null}

      {props.isSample === true ? (
        <div className="mt-2 space-y-1 rounded border border-border bg-muted/30 p-2" data-testid="sample-review-evidence">
          <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)}>
            Sample manifest: {props.manifestVersion?.trim() || "Committed manifest id was not stored."}
          </p>
          <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)}>
            Sample sponsor paragraph: {props.sampleSponsorParagraph?.trim() || "Sample sponsor paragraph was not stored."}
          </p>
          <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)}>Sample. Not a customer result.</p>
        </div>
      ) : null}

      <details className="mt-2 rounded border border-neutral-200 p-2 dark:border-neutral-800" data-testid="run-detail-first-review-spine-detail-disclosure">
        <summary className={cn("cursor-pointer font-medium", OPERATOR_TYPOGRAPHY.helper)}>
          Spine detail (counts, dispositions, policy, provenance)
        </summary>
        <div className="mt-2 space-y-2">
      <p
        className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
        data-testid="run-detail-first-review-spine-classification"
      >
        {summary.classificationCountsStored
          ? `Decision-grade: ${summary.decisionGradeCount} · Checklist: ${summary.checklistCount}${
              summary.uncitedCount > 0 ? ` · Uncited: ${summary.uncitedCount}` : ""
            }${summary.evidenceReferenceCountNotStored ? " · Evidence reference count was not stored." : ""}`
          : FIRST_REVIEW_SPINE_CLASSIFICATION_COUNTS_NOT_STORED}
      </p>

      {summary.treatmentSummaryLine !== null ? (
        <p
          className={cn("m-0 mt-2 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
          data-testid="run-detail-first-review-spine-treatment"
        >
          {summary.treatmentSummaryLine}
        </p>
      ) : null}

      <p
        className={cn("m-0 mt-2 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
        data-testid="run-detail-first-review-spine-disposition"
      >
        {summary.dispositionCountsStored
          ? `Dispositions recorded: ${summary.recordedDispositionCount}${
              summary.openDecisionGradeDispositionCount > 0
                ? ` · Open decision-grade: ${summary.openDecisionGradeDispositionCount}`
                : ""
            }`
          : FIRST_REVIEW_SPINE_DISPOSITIONS_NOT_STORED}
      </p>

      {summary.showDispositionNextAction ? (
        <p
          className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
          data-testid="run-detail-first-review-spine-disposition-next-action"
        >
          Record dispositions on open decision-grade findings before sponsor send. Use the button above when it is shown.
        </p>
      ) : null}

      {summary.semanticSupportLine !== null ? (
        <p
          className={cn("m-0 mt-2 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
          data-testid="run-detail-first-review-spine-semantic-support"
        >
          {summary.semanticSupportLine}
        </p>
      ) : null}

      {summary.showLaneBHonesty ? (
        <p
          className={cn("m-0 mt-2 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
          data-testid="run-detail-first-review-spine-lane-b-honesty"
        >
          {SEMANTIC_SUPPORT_BAND_ASYNC_MAY_LAG_COPY}
        </p>
      ) : null}

      <PolicyPackInfluenceHonestyChip
        className="mt-2"
        unmappedFindingCount={props.unmappedFindingCount}
      />

      <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
        <Link
          href={POLICY_PACK_DELTA_DEMO_HELP_PATH}
          className={OPERATOR_LINK.inline}
          data-testid="run-detail-first-review-spine-pack-delta-demo-link"
        >
          Policy-pack delta demo (sample runbook, not this review).
        </Link>
      </p>

      {trimmedRunId.length > 0 ? (
        <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
          <Link
            href={resolveLibReviewProvenanceHref(trimmedRunId, props.architectureId)}
            className={OPERATOR_LINK.inline}
            data-testid="run-detail-first-review-spine-provenance-link"
          >
            Review provenance (linkage graph for this review)
          </Link>
        </p>
      ) : null}
        </div>
      </details>
    </section>
  );
}
