import Link from "next/link";

import { ArchitectureIntelligenceProductRoundTrip } from "@/app/(operator)/architecture/architecture-intelligence/_sections/ArchitectureIntelligenceProductRoundTrip";
import { ArchitectureIntelligenceResultSection } from "@/app/(operator)/architecture/architecture-intelligence/_sections/ArchitectureIntelligenceResultSection";
import { ArchitectureIntelligenceRunSummary } from "@/components/architecture-intelligence/ArchitectureIntelligenceRunSummary";
import { ArchitectureRecommendationProvenanceChip } from "@/components/architecture-intelligence/ArchitectureRecommendationProvenanceChip";
import { SimulatorModeAiOperationNotice } from "@/components/usability/SimulatorModeAiOperationNotice";
import type {
  ClosedLoopReasoningResult,
  FramingQuestion,
  SpecialistReviewFinding,
} from "@/app/(operator)/architecture/architecture-intelligence/_sections/architecture-intelligence-types";
import { resolvePublishBlockedAlertMessage } from "@/lib/architecture/architecture-intelligence-framing-interview";
import {
  ARCHITECTURE_INTELLIGENCE_ADVERSARIAL_COUNT_NOT_STORED,
  formatArchitectureIntelligenceIntegrityLabel,
  formatArchitectureIntelligenceReasoningConclusion,
  formatArchitectureIntelligenceReasoningSeverity,
  formatArchitectureIntelligenceSemanticAssessment,
} from "@/lib/architecture/architecture-intelligence-reasoning-finding-display";
import { ARCHITECTURE_INTELLIGENCE_FINDING_TITLE_NOT_STORED } from "@/lib/architecture/architecture-intelligence-findings";
import { governanceFindingInspectHref } from "@/components/governance/findings/governance-findings-navigation";
import { SeverityTag } from "@/components/ui/severity-tag";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { Label } from "@/components/ui/label";
import { Textarea } from "@/components/ui/textarea";
import { TechnicalIdDisclosure } from "@/components/usability/TechnicalIdDisclosure";
import { findingJobViewLaneLead } from "@/lib/findings/finding-job-view-lane-lead";
import { buildReviewFindingsTabHref } from "@/lib/findings/review-findings-job-view-url";
import { isBuyerPolishedOperatorShellEnv } from "@/lib/demo-ui-env";
import { OPERATOR_LINK, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { cn } from "@/lib/utils";

type ArchitectureIntelligenceReasoningResultsProps = {
  result: ClosedLoopReasoningResult;
  findings: SpecialistReviewFinding[];
  interviewQuestions: FramingQuestion[];
  interviewAnswers: Record<string, string>;
  onInterviewAnswerChange: (questionId: string, value: string) => void;
  onResubmitAnswers: () => void;
  isBusy: boolean;
};

const inventoryProbeLabels = {
  Refuted: "Refuted",
  SurvivedWithinTestedScope: "Survived within tested scope",
  Untestable: "Untestable",
  HumanReviewRequired: "Human review required",
};

export function ArchitectureIntelligenceReasoningResults(props: ArchitectureIntelligenceReasoningResultsProps) {
  const buyerPolishedShell = isBuyerPolishedOperatorShellEnv();
  const integrityPassedFindingIds = props.result.integrityPassedFindingIds;
  const integritySet = integrityPassedFindingIds == null ? null : new Set(integrityPassedFindingIds);
  const validationById = new Map(
    (props.result.validationResults ?? []).map((validation) => [validation.findingId, validation]),
  );
  const runId = props.result.runId?.trim() ?? "";
  const adversarialPayload = props.result.adversarial;
  const adversarialChallengeCount = adversarialPayload?.challenges?.length ?? 0;
  const adversarialSubstantiatedDisplay =
    adversarialPayload === undefined
      ? ARCHITECTURE_INTELLIGENCE_ADVERSARIAL_COUNT_NOT_STORED
      : adversarialPayload.substantiatedFindings === undefined
        ? ARCHITECTURE_INTELLIGENCE_ADVERSARIAL_COUNT_NOT_STORED
        : String(adversarialPayload.substantiatedFindings.length);
  const adversarialChallengesDisplay =
    adversarialPayload === undefined
      ? ARCHITECTURE_INTELLIGENCE_ADVERSARIAL_COUNT_NOT_STORED
      : adversarialPayload.challenges === undefined
        ? ARCHITECTURE_INTELLIGENCE_ADVERSARIAL_COUNT_NOT_STORED
        : String(adversarialPayload.challenges.length);
  const verifyHypothesesLaneHref =
    runId.length > 0 && adversarialChallengeCount > 0
      ? buildReviewFindingsTabHref(runId, "verify-hypotheses")
      : null;
  return (
    <div className="space-y-4" data-testid="architecture-intelligence-reasoning-results">
      <SimulatorModeAiOperationNotice testId="architecture-intelligence-reasoning-simulator-notice" />
      {props.result.publishBlocked ? (
        <p
          role="alert"
          data-testid="architecture-intelligence-publish-blocked"
          className={cn(
            "rounded-md border border-rose-600/40 bg-al-surface-raised p-2 text-al-text-primary",
            OPERATOR_TYPOGRAPHY.body,
          )}
        >
          {resolvePublishBlockedAlertMessage(props.result)}
        </p>
      ) : null}

      {props.result.budgetRejected ? (
        <p
          role="alert"
          data-testid="architecture-intelligence-budget-rejected"
          className={cn(
            "rounded-md border border-rose-600/40 bg-al-surface-raised p-2 text-al-text-primary",
            OPERATOR_TYPOGRAPHY.body,
          )}
        >
          Analysis not started: {props.result.budgetRejectReason ?? "Pre-flight AI budget admission rejected this analysis."}
        </p>
      ) : null}

      <ArchitectureIntelligenceRunSummary
        result={props.result}
        testIdPrefix="architecture-intelligence"
      />

      {buyerPolishedShell && props.result.runId ? (
        <p className={cn("text-al-text-secondary", OPERATOR_TYPOGRAPHY.body)} data-testid="architecture-intelligence-run-id">
          <TechnicalIdDisclosure label="Run" value={props.result.runId} />
        </p>
      ) : null}

      <ArchitectureIntelligenceProductRoundTrip
        runId={props.result.runId}
        publishedToProduct={props.result.publishedToProduct === true}
        publishedRecommendationCount={props.result.publishedRecommendationCount}
        publishSkipReason={props.result.publishSkipReason}
      />

      {props.result.publishedToProduct && props.result.publishedFindingsSnapshotId ? (
        <p className={cn("text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)} data-testid="architecture-intelligence-published">
          Findings snapshot{" "}
          <TechnicalIdDisclosure label="Snapshot" value={props.result.publishedFindingsSnapshotId} />
        </p>
      ) : null}

      <ArchitectureIntelligenceResultSection title="Interview questions" testId="architecture-intelligence-interview">
        {props.interviewQuestions.length === 0 ? (
          <p className={cn("text-al-text-secondary", OPERATOR_TYPOGRAPHY.body)}>No open interview questions.</p>
        ) : (
          <div className="space-y-3">
            {props.interviewQuestions.map((question) => (
              <div key={question.questionId} className="space-y-1">
                <Label htmlFor={`interview-${question.questionId}`}>{question.prompt}</Label>
                <Textarea
                  id={`interview-${question.questionId}`}
                  data-testid={`architecture-intelligence-interview-${question.questionId}`}
                  value={props.interviewAnswers[question.questionId] ?? question.confirmedAnswer ?? ""}
                  onChange={(event) => props.onInterviewAnswerChange(question.questionId, event.target.value)}
                  rows={2}
                  disabled={props.isBusy}
                />
              </div>
            ))}
            <Button
              type="button"
              data-testid="architecture-intelligence-resubmit-answers"
              disabled={props.isBusy}
              onClick={props.onResubmitAnswers}
            >
              Re-run with answers
            </Button>
          </div>
        )}
      </ArchitectureIntelligenceResultSection>

      <ArchitectureIntelligenceResultSection title="Findings" testId="architecture-intelligence-findings">
        {props.findings.length === 0 ? (
          <p className={cn("text-al-text-secondary", OPERATOR_TYPOGRAPHY.body)}>No findings returned.</p>
        ) : (
          <ul className="m-0 list-none space-y-2 p-0">
            {props.findings.map((finding, index) => {
              const titleTrimmed = finding.title?.trim() ?? "";
              const findingTitle =
                titleTrimmed.length > 0 ? titleTrimmed : ARCHITECTURE_INTELLIGENCE_FINDING_TITLE_NOT_STORED;
              const findingId = finding.findingId ?? `${findingTitle}-${index}`;
              const validation = validationById.get(findingId);
              const product = props.result.productFindings?.find((item) => item.findingId === findingId);
              const provenanceBucket = product?.properties?.["architectureIntelligence.provenancePresentation"];
              const integrityLabel = formatArchitectureIntelligenceIntegrityLabel({
                findingId: finding.findingId,
                integritySet,
                validationPassed: validation?.overallPassedIntegrity,
              });
              const severityLabel = formatArchitectureIntelligenceReasoningSeverity(finding.severity);
              const conclusionLabel = formatArchitectureIntelligenceReasoningConclusion(finding.conclusion);
              const severityStored = (finding.severity?.trim() ?? "").length > 0;
              const integrityPassed =
                integrityLabel === "passed"
                  ? true
                  : integrityLabel === "failed / not cited"
                    ? false
                    : null;
              const publishedInspectHref =
                props.result.publishedToProduct === true &&
                (props.result.runId?.trim().length ?? 0) > 0 &&
                (finding.findingId?.trim().length ?? 0) > 0
                  ? governanceFindingInspectHref(props.result.runId!, finding.findingId!)
                  : null;

              return (
                <li key={findingId}>
                  <Card
                    data-integrity-passed={
                      integrityPassed === null ? "unknown" : integrityPassed ? "true" : "false"
                    }
                  >
                    <CardHeader className="pb-2">
                      <CardTitle className={OPERATOR_TYPOGRAPHY.sectionTitle}>{findingTitle}</CardTitle>
                    </CardHeader>
                    <CardContent className={cn("space-y-1 pt-0", OPERATOR_TYPOGRAPHY.body)}>
                      <div className="flex flex-wrap items-center gap-2">
                        <span className="text-al-text-secondary">Severity:</span>
                        {severityStored ? (
                          <SeverityTag severity={finding.severity} />
                        ) : (
                          <span className={cn("text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
                            {severityLabel}
                          </span>
                        )}
                      </div>
                      <p className="m-0">Conclusion: {conclusionLabel}</p>
                      <p className="m-0">Integrity: {integrityLabel}</p>
                      {provenanceBucket ? <p className="m-0">Provenance: {provenanceBucket}</p> : null}
                      <p className="m-0">
                        Semantic assessment:{" "}
                        {formatArchitectureIntelligenceSemanticAssessment(validation?.semanticAssessment)}
                      </p>
                      {publishedInspectHref ? (
                        <p className="m-0">
                          <Link
                            className={OPERATOR_LINK.inline}
                            href={publishedInspectHref}
                            data-testid={`architecture-intelligence-finding-inspect-${finding.findingId}`}
                          >
                            Open evidence trace
                          </Link>
                        </p>
                      ) : null}
                    </CardContent>
                  </Card>
                </li>
              );
            })}
          </ul>
        )}
      </ArchitectureIntelligenceResultSection>

      <ArchitectureIntelligenceResultSection title="Adversarial lanes" testId="architecture-intelligence-adversarial">
        <p className={cn("text-al-text-secondary", OPERATOR_TYPOGRAPHY.body)}>
          Substantiated: {adversarialSubstantiatedDisplay} · Challenges: {adversarialChallengesDisplay}
        </p>
        {adversarialChallengeCount > 0 ? (
          <p className={cn("m-0 mt-2 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
            {findingJobViewLaneLead("verify-hypotheses")}
          </p>
        ) : null}
        {verifyHypothesesLaneHref !== null ? (
          <p className="m-0 mt-2">
            <Link
              href={verifyHypothesesLaneHref}
              className={cn(OPERATOR_LINK.inline, "font-medium")}
              data-testid="architecture-intelligence-adversarial-verify-lane-link"
            >
              Open verify-hypotheses lane on the findings list
            </Link>
          </p>
        ) : null}
        {adversarialPayload?.challenges != null && adversarialPayload.challenges.length > 0 ? (
          <ul className="m-0 list-disc space-y-1 pl-5">
            {adversarialPayload.challenges.map((challenge, index) => (
              <li key={`${challenge.hypothesis}-${index}`} className={OPERATOR_TYPOGRAPHY.body}>
                {challenge.hypothesis}
                {challenge.inventoryProbe == null
                  ? ` — ${challenge.falsificationEvidenceNeeded}`
                  : ` — ${inventoryProbeLabels[challenge.inventoryProbe.outcome] ?? "Outcome unavailable"}. ${challenge.inventoryProbe.coverage}`}
              </li>
            ))}
          </ul>
        ) : (
          <p className={cn("text-al-text-secondary", OPERATOR_TYPOGRAPHY.body)}>
            {adversarialPayload === undefined
              ? "Adversarial lane counts were not returned."
              : "No active adversarial challenges."}
          </p>
        )}
      </ArchitectureIntelligenceResultSection>

      <ArchitectureIntelligenceResultSection title="Recommendations" testId="architecture-intelligence-recommendations">
        {props.result.recommendations.length === 0 ? (
          <p className={cn("text-al-text-secondary", OPERATOR_TYPOGRAPHY.body)}>No recommendations returned.</p>
        ) : (
          <ul className="m-0 list-none space-y-2 p-0">
            {props.result.recommendations.map((recommendation) => (
              <li key={recommendation.recommendationId}>
                <Card>
                  <CardHeader className="pb-2">
                    <div className="flex flex-wrap items-start justify-between gap-2">
                      <CardTitle className={OPERATOR_TYPOGRAPHY.sectionTitle}>{recommendation.problem}</CardTitle>
                      <ArchitectureRecommendationProvenanceChip provenance={recommendation.provenance} />
                    </div>
                  </CardHeader>
                  <CardContent className={cn("space-y-2 pt-0", OPERATOR_TYPOGRAPHY.body)}>
                    <p className="m-0">{recommendation.proposedChange}</p>
                    {recommendation.evidence?.trim().length ? (
                      <p className="m-0 text-al-text-secondary">Evidence: {recommendation.evidence}</p>
                    ) : (
                      <p
                        className="m-0 text-al-text-secondary"
                        data-testid="architecture-recommendation-missing-evidence"
                      >
                        Evidence: not cited — treat as advisory until reviewed.
                      </p>
                    )}
                  </CardContent>
                </Card>
              </li>
            ))}
          </ul>
        )}
      </ArchitectureIntelligenceResultSection>

      <ArchitectureIntelligenceResultSection title="Must-not-fail violations" testId="architecture-intelligence-violations">
        {props.result.mustNotFailViolations.length === 0 ? (
          <p className={cn("text-al-text-secondary", OPERATOR_TYPOGRAPHY.body)}>No must-not-fail violations.</p>
        ) : (
          <ul className="m-0 list-disc space-y-1 pl-5">
            {props.result.mustNotFailViolations.map((violation, index) => (
              <li key={`${violation.class}-${index}`} className={OPERATOR_TYPOGRAPHY.body}>
                [{violation.class}] {violation.message}
                {violation.blocked ? " (blocked)" : ""}
              </li>
            ))}
          </ul>
        )}
      </ArchitectureIntelligenceResultSection>
    </div>
  );
}
