"use client";

import { cn } from "@/lib/utils";
import Link from "next/link";

import { FindingOptionalArtifactUnavailable } from "@/components/findings/FindingOptionalArtifactUnavailable";
import { FindingPolicyCitationHero } from "@/components/findings/FindingPolicyCitationHero";
import { IntegrationConnectChecklist } from "@/components/integrations/IntegrationConnectChecklist";
import {
  OperatorEvidenceLimitsFooter,
  type OperatorEvidenceLimitsExecutionProps,
} from "@/components/operator/OperatorEvidenceLimitsFooter";
import { useProductLine } from "@/components/product-line/ProductLineProvider";
import { OperatorPageContainer } from "@/components/operator/OperatorPageContainer";
import { OperatorPageHeader } from "@/components/operator/OperatorPageHeader";
import { SecurityEvidencePathInspectPanel } from "@/components/security/SecurityEvidencePathInspectPanel";
import { resolveFindingsQueueNavHref } from "@/lib/findings/finding-evidence-navigation";
import { CanonicalObjectSecondaryViewStrip } from "@/components/usability/CanonicalObjectSecondaryViewStrip";
import { PageContextualHelpButton } from "@/components/usability/PageContextualHelpButton";
import { buildCanonicalObjectSecondaryView } from "@/lib/canonical-object-home-registry";
import type { ApiLoadFailureState } from "@/lib/api-load-failure";
import { ARCHITECTURE_REVIEW_VOCABULARY } from "@/lib/vocabulary/architecture-review-vocabulary";
import {
  findingDetailHeadingTitle,
  findingDetailLeadSentence,
  findingInspectPageEyebrow,
} from "@/lib/findings/finding-display-from-inspect";
import { formatFindingHumanReviewStatusLabel } from "@/lib/findings/finding-human-review-display";
import { resolveFindingHumanReviewDispositionDivergence } from "@/lib/findings/finding-human-review-disposition-divergence";
import {
  EVIDENCE_TRACE_PAGE_SUBTITLE,
  getFindingDetailHref,
  getFindingEvidenceTraceHref,
} from "@/lib/findings/finding-evidence-navigation";
import {
  GOVERNANCE_ACTION_REGION_LEAD,
  GOVERNANCE_ACTION_REGION_TITLE,
} from "@/lib/findings/finding-governance-action-copy";
import { findingRecommendedActionParagraph } from "./_sections/finding-detail-route-display";
import { findingIdsAlignForInspectRoute } from "@/lib/load-finding-inspect-for-route";
import { resolveProductionEvalChromeFromStorage } from "@/lib/resolve-production-eval-chrome-from-storage";
import { useWorkspaceMode } from "@/components/WorkspaceModeProvider";
import {
  buildFindingPolicyEvidenceCitationsFromInspect,
  resolvePolicyTraceExcerptFromInspect,
} from "@/lib/findings/finding-policy-evidence-citations";
import { OPERATOR_LAYOUT, OPERATOR_LINK, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { isSecureNowProductLine } from "@/lib/product-line/securenow-cloud-platform-policy";
import { HELP_PAGE_LAYOUT } from "@/lib/help/help-page-layout";
import type { StatedConstraintContext } from "@/lib/review-quality/assumption-and-severity";
import { buildSeverityConstraintNoteForInspectPayload } from "@/lib/review-quality/finding-severity-constraint-note";
import { classifyInspectPayloadJobView } from "@/lib/findings/finding-inspect-job-view";
import {
  resolveFindingInspectCompleteFromPayload,
  resolveFindingInspectEmphasizedStepId,
  resolveFindingInspectSteps,
} from "@/lib/finding-inspect-checklist";
import { FindingTemporalConclusionHoldView } from "@/components/findings/FindingTemporalConclusionHoldView";
import type { FindingInspectPayload } from "@/types/finding-inspect";

import { FindingEvidenceTraceBuyerChrome } from "./FindingEvidenceTraceBuyerChrome";
import { FindingEvidenceTraceBreadcrumb } from "./FindingEvidenceTraceBreadcrumb";
import { evidenceTracePageSubtitle, EVIDENCE_TRACE_FIRST_VIEWPORT_ID, EVIDENCE_TRACE_PRIMARY_CONTENT_ID, EVIDENCE_TRACE_SKIP_LINK_LABEL, EVIDENCE_TRACE_SKIP_TARGET_ID } from "./evidence-trace-page-copy";
import { EVIDENCE_TRACE_CLAIM_DISCIPLINE } from "@/lib/evidence-trace-evidence-copy";

import { FindingSeverityConstraintNote } from "@/components/findings/FindingSeverityConstraintNote";
import { FindingJobViewLaneCallout } from "@/components/findings/FindingJobViewLaneCallout";
import { FindingInspectFindingBody } from "./FindingInspectFindingBody";
import { FindingInspectGovernanceStickinessPanel } from "./FindingInspectGovernanceStickinessPanel";
import { FindingInspectItsmWorkflowPanel } from "./FindingInspectItsmWorkflowPanel";
import { FindingInspectNextFindingEvidenceFooterClient } from "./_sections/FindingInspectNextFindingEvidenceFooterClient";
import { RunDetailNextReviewFooterClient } from "@/app/(operator)/architecture/reviews/[reviewId]/_sections/RunDetailNextReviewFooterClient";

/** Compares authority run ids from URL vs API (hyphenated vs `N` GUID, case). */
export function sameAuthorityRunId(a: string, b: string): boolean {
  const norm = (s: string) => s.replace(/-/g, "").toLowerCase();

  return norm(String(a)) === norm(String(b));
}

export type FindingInspectViewProps = {
  runId: string;
  decodedFindingId: string;
  payload: FindingInspectPayload | null;
  failure: ApiLoadFailureState | null;
  runExecutionFootnote?: OperatorEvidenceLimitsExecutionProps | null;
  readonly approvedDecisionTitles?: readonly string[];
  readonly statedConstraintContext?: StatedConstraintContext | null;
  readonly findingsQueueRunId?: string | null;
  readonly parentArchitectureId?: string | null;
};

/**
 * Evidence trace UI (payload / rule / evidence / audit). The RSC page loads data and passes props;
 * Vitest targets this module so mocks do not fight Next async server entrypoints.
 */
export function FindingInspectView({
  runId,
  decodedFindingId,
  payload,
  failure,
  runExecutionFootnote = null,
  approvedDecisionTitles = [],
  statedConstraintContext = null,
  findingsQueueRunId = null,
  parentArchitectureId = null,
}: FindingInspectViewProps) {
  const buyerPolishedShell = resolveProductionEvalChromeFromStorage();
  const { productLine } = useProductLine();
  const { isWorkingMode } = useWorkspaceMode();
  const showSecureNowPathInspect = isSecureNowProductLine(productLine);
  const findingsQueueNavHref = resolveFindingsQueueNavHref({
    findingsQueueRunId,
    architectureId: parentArchitectureId,
    isWorkingMode,
    productLine,
  });

  if (failure || !payload) {
    if (buyerPolishedShell && failure) {
      return (
        <OperatorPageContainer variant="dashboard" className="space-y-4 p-6">
          <OperatorPageHeader
            navHref={findingsQueueNavHref}
            title="Evidence trace"
            headingLevel="h1"
            actions={buyerPolishedShell ? undefined : <PageContextualHelpButton />}
          />
          <FindingOptionalArtifactUnavailable
            heading="Evidence trace temporarily unavailable"
            body="ArchLucid could not load the evidence trace for this finding right now."
            tryNext="Return to the finding summary or open the review findings list."
            buyerPolishedShell
            failure={failure}
          />
        </OperatorPageContainer>
      );
    }

    return (
      <OperatorPageContainer variant="dashboard" className="space-y-4 p-6">
        <OperatorPageHeader navHref={findingsQueueNavHref} title="Technical inspection" headingLevel="h1" />
        <FindingOptionalArtifactUnavailable
          heading="Evidence trace unavailable"
          body={failure?.message ?? "Finding inspector unavailable."}
          failure={failure}
        />
      </OperatorPageContainer>
    );
  }

  if (!sameAuthorityRunId(payload.runId, runId)) {
    return (
      <OperatorPageContainer variant="dashboard" className="space-y-4 p-6">
        <p className={cn("text-al-text-primary", OPERATOR_TYPOGRAPHY.body)}>
          {buyerPolishedShell
            ? "This finding belongs to a different review than the one in this URL."
            : (
                <>
                  This finding belongs to review{" "}
                  <span className="font-mono">
                    {payload.runId?.trim() ? payload.runId : "Review run id was not stored."}
                  </span>{" "}
                  ({ARCHITECTURE_REVIEW_VOCABULARY.correlationIdFieldBridge}), not the review in this URL.
                </>
              )}
        </p>
        <Link
          href={getFindingEvidenceTraceHref(payload.runId, decodedFindingId)}
          className={OPERATOR_LINK.nav}
        >
          Open the correct evidence trace
        </Link>
      </OperatorPageContainer>
    );
  }

  if (!findingIdsAlignForInspectRoute(decodedFindingId, payload.findingId)) {
    return (
      <OperatorPageContainer variant="dashboard" className="space-y-4 p-6">
        <p className={cn("text-al-text-primary", OPERATOR_TYPOGRAPHY.body)}>
          This inspection payload corresponds to finding{" "}
          <span className="font-mono">{payload.findingId}</span>, not{" "}
          <span className="font-mono">{decodedFindingId}</span>.
        </p>
        <Link
          href={getFindingEvidenceTraceHref(runId, payload.findingId)}
          className={OPERATOR_LINK.nav}
        >
          Open the evidence trace for finding {payload.findingId}
        </Link>
      </OperatorPageContainer>
    );
  }

  if (payload.temporalConclusionHold != null) {
    return <FindingTemporalConclusionHoldView payload={payload} backHref={findingsQueueNavHref} />;
  }

  const findingTitle = findingDetailHeadingTitle(payload);
  // TB-1826: finding-first H1 so buyers can name the finding from the first viewport.
  const inspectHeroTitle = findingTitle;
  const findingDetailHref = getFindingDetailHref(runId, decodedFindingId, findingsQueueRunId);
  const evidenceTraceSecondaryViewPresentation = buildCanonicalObjectSecondaryView(
    "finding",
    "findingEvidenceTrace",
    { runId, findingId: decodedFindingId },
  );
  const policyCitationModel = buildFindingPolicyEvidenceCitationsFromInspect(runId, decodedFindingId, payload);
  const policyTraceExcerpt = resolvePolicyTraceExcerptFromInspect(payload);
  const recommendedActionText =
    payload !== null ? findingRecommendedActionParagraph(payload, decodedFindingId) : "";
  const severityConstraintNote =
    payload !== null
      ? buildSeverityConstraintNoteForInspectPayload(payload, statedConstraintContext)
      : null;
  const findingJobView = payload !== null ? classifyInspectPayloadJobView(payload) : null;
  const humanReviewDispositionDivergence = resolveFindingHumanReviewDispositionDivergence({
    humanReviewStatus: payload.humanReviewStatus,
    latestDisposition: payload.latestDisposition ?? null,
    latestDispositionRowVersionBase64: payload.latestDispositionRowVersionBase64 ?? null,
  });
  const scopedRunId = runId.trim();
  const findingInspectSteps = resolveFindingInspectSteps({
    reviewPicked: scopedRunId.length > 0,
    evidenceLoaded: payload !== null,
    inspectComplete: resolveFindingInspectCompleteFromPayload({
      evidenceCount: payload.evidence.length,
      decisionRuleId: payload.decisionRuleId,
      reasoningTrace: payload.reasoningTrace,
    }),
  });
  const findingInspectEmphasizedStepId = resolveFindingInspectEmphasizedStepId({
    reviewPicked: scopedRunId.length > 0,
    evidenceLoaded: payload !== null,
    inspectComplete: resolveFindingInspectCompleteFromPayload({
      evidenceCount: payload.evidence.length,
      decisionRuleId: payload.decisionRuleId,
      reasoningTrace: payload.reasoningTrace,
    }),
  });

  const evidenceTracePageHeader = (
    <OperatorPageHeader
      navHref={findingsQueueNavHref}
      title={inspectHeroTitle}
      headingLevel="h1"
      breadcrumb={
        buyerPolishedShell ? (
          <FindingEvidenceTraceBreadcrumb findingDetailHref={findingDetailHref} findingLabel={findingTitle} />
        ) : (
          <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
            {findingInspectPageEyebrow(payload)}
          </p>
        )
      }
      subtitle={
        buyerPolishedShell ? (
          <p className="m-0">{evidenceTracePageSubtitle(buyerPolishedShell)}</p>
        ) : (
          <>
            <p className="m-0">{EVIDENCE_TRACE_PAGE_SUBTITLE}</p>
            <p className="m-0 mt-2">{findingDetailLeadSentence(payload)}</p>
          </>
        )
      }
      claimDiscipline={EVIDENCE_TRACE_CLAIM_DISCIPLINE}
      claimDisciplineTestId="finding-eru-claim-discipline"
      subtitleClassName="max-w-3xl leading-relaxed"
      actions={buyerPolishedShell ? undefined : <PageContextualHelpButton />}
    >
      {!buyerPolishedShell ? (
        <p className={cn("m-0 mt-1 text-al-text-secondary", OPERATOR_TYPOGRAPHY.body)}>
          Finding <span className={cn("font-mono", OPERATOR_TYPOGRAPHY.micro)}>{decodedFindingId}</span> — review record{" "}
          <span className={cn("font-mono", OPERATOR_TYPOGRAPHY.micro)}>
            {payload.manifestVersion?.trim() ? payload.manifestVersion : "Review record version was not stored."}
          </span>
        </p>
      ) : null}
      <p className="m-0">
        <Link
          href={findingDetailHref}
          className={cn(OPERATOR_LINK.inline, "font-medium")}
          data-testid="evidence-trace-back-to-finding"
        >
          Back to finding
        </Link>
      </p>
    </OperatorPageHeader>
  );

  const evidenceTraceWorkspaceBody = (
    <>
      {policyCitationModel.pack !== null || policyCitationModel.policy !== null ? (
        <FindingPolicyCitationHero model={policyCitationModel} traceExcerpt={policyTraceExcerpt} />
      ) : null}

      <FindingInspectFindingBody runId={runId} decodedFindingId={decodedFindingId} payload={payload} variant="inspect" />

      {severityConstraintNote !== null ? <FindingSeverityConstraintNote note={severityConstraintNote} /> : null}

      {findingJobView !== null ? <FindingJobViewLaneCallout jobView={findingJobView} runId={runId} /> : null}
    </>
  );

  return (
    <OperatorPageContainer variant="dashboard" className={cn("p-4", OPERATOR_LAYOUT.sectionStack)} data-testid="finding-inspect-view">
      <CanonicalObjectSecondaryViewStrip
        presentation={evidenceTraceSecondaryViewPresentation}
        testId="evidence-trace-secondary-view-strip"
      />
      {!buyerPolishedShell ? (
        <IntegrationConnectChecklist
          title="Evidence trace checklist"
          steps={findingInspectSteps}
          emphasizedStepId={findingInspectEmphasizedStepId}
          testIdPrefix="finding-evidence-trace"
        />
      ) : null}
      <section
        className="space-y-4"
        aria-label={inspectHeroTitle}
        data-testid="finding-evidence-trace-region"
      >
        {buyerPolishedShell ? (
          <>
            <a href={`#${EVIDENCE_TRACE_SKIP_TARGET_ID}`} className={HELP_PAGE_LAYOUT.technicalReferenceSkipLink}>
              {EVIDENCE_TRACE_SKIP_LINK_LABEL}
            </a>

            <div
              id={EVIDENCE_TRACE_PRIMARY_CONTENT_ID}
              data-testid={EVIDENCE_TRACE_PRIMARY_CONTENT_ID}
              className={cn("scroll-mt-24", OPERATOR_LAYOUT.sectionStack)}
            >
              <div data-testid="evidence-trace-workspace-header">{evidenceTracePageHeader}</div>

              <div
                id={EVIDENCE_TRACE_FIRST_VIEWPORT_ID}
                data-testid={EVIDENCE_TRACE_FIRST_VIEWPORT_ID}
                className={cn(
                  "scroll-mt-24 border-b border-neutral-200 pb-6 dark:border-neutral-800",
                  OPERATOR_LAYOUT.sectionStack,
                )}
              >
                <FindingEvidenceTraceBuyerChrome runId={runId} findingId={decodedFindingId} />
                {evidenceTraceWorkspaceBody}
              </div>

              <IntegrationConnectChecklist
                title="Evidence trace checklist"
                steps={findingInspectSteps}
                emphasizedStepId={findingInspectEmphasizedStepId}
                testIdPrefix="finding-evidence-trace"
              />
            </div>
          </>
        ) : (
          <>
            <div>{evidenceTracePageHeader}</div>
            <FindingEvidenceTraceBuyerChrome runId={runId} findingId={decodedFindingId} />
            {evidenceTraceWorkspaceBody}
          </>
        )}
      </section>

      {showSecureNowPathInspect ? (
        <SecurityEvidencePathInspectPanel findingId={decodedFindingId} linkedRunId={runId} />
      ) : null}

      <section
        className="space-y-4 rounded-lg border border-neutral-200 bg-neutral-50/60 p-5 dark:border-neutral-800 dark:bg-neutral-900/30"
        aria-labelledby="governance-action-region-heading"
        data-testid="finding-governance-action-region"
      >
        <div className="space-y-1">
          <h2
            id="governance-action-region-heading"
            className={cn("m-0 text-al-text-primary", OPERATOR_TYPOGRAPHY.sectionTitle)}
          >
            {GOVERNANCE_ACTION_REGION_TITLE}
          </h2>
          <p className={cn("m-0 max-w-3xl text-al-text-secondary", OPERATOR_TYPOGRAPHY.body)}>
            {GOVERNANCE_ACTION_REGION_LEAD}
          </p>
        </div>

        <FindingInspectGovernanceStickinessPanel
          findingId={decodedFindingId}
          runId={runId}
          initialAssignedToUserId={payload.assignedToUserId}
          initialRemediationDueUtc={payload.remediationDueUtc}
          recommendation={recommendedActionText}
          recommendedActions={payload.recommendedActions}
          approvedDecisionTitles={approvedDecisionTitles}
          latestDispositionRowVersionBase64={payload.latestDispositionRowVersionBase64}
          conditionalRiskAcceptanceFindingSuppressed={payload.conditionalRiskAcceptanceFindingSuppressed === true}
          conditionalRiskAcceptanceLifecycleOutcomeWire={payload.conditionalRiskAcceptanceLifecycleOutcomeWire}
        />

        <FindingInspectItsmWorkflowPanel
          findingId={decodedFindingId}
          parentArchitectureId={parentArchitectureId}
          humanReviewStatusLabel={formatFindingHumanReviewStatusLabel(payload.humanReviewStatus)}
          humanReviewDispositionDivergence={humanReviewDispositionDivergence}
        />
      </section>

      <OperatorEvidenceLimitsFooter
        runId={runId}
        execution={runExecutionFootnote}
        inspectMetadata={{
          modelDeploymentName: payload.modelDeploymentName ?? null,
          modelAlias: payload.modelAlias ?? null,
          promptTemplateVersion: payload.promptTemplateVersion ?? null,
        }}
      />

      <FindingInspectNextFindingEvidenceFooterClient runId={runId} findingId={decodedFindingId} />
      <RunDetailNextReviewFooterClient runId={runId} />
    </OperatorPageContainer>
  );
}
