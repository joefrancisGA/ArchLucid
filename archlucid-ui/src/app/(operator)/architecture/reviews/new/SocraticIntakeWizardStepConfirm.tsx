"use client";

import { graphemePrefix } from "@/lib/unicode-text-boundaries";
import { cn } from "@/lib/utils";

import { EvidenceGapForecastPanel } from "@/components/evidence/EvidenceGapForecastPanel";
import { InlineMetadataLabel } from "@/components/InlineMetadataLabel";
import { ReviewStartLoadingButton } from "@/components/review-intake/ReviewStartLoadingButton";
import { WizardPolicyPackCloudMismatchCallout } from "@/components/wizard/WizardPolicyPackCloudMismatchCallout";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardDescription, CardFooter, CardHeader, CardTitle } from "@/components/ui/card";
import { BUYER_START_ARCHITECTURE_REVIEW_CTA } from "@/lib/buyer/buyer-polish-copy";
import { REVIEW_START_LOADING_LABEL } from "@/lib/review-start-progress-copy";
import {
  GUIDED_INTAKE_CONFIRM_INTENT_NOT_STORED_YET,
  GUIDED_INTAKE_CONFIRM_OUTCOME_NOT_STORED_YET,
  GUIDED_INTAKE_CONFIRM_SYSTEM_NOT_STORED_YET,
  GUIDED_INTAKE_CONFIRMED_SCOPE_INFERRED_SUMMARY_HEADING,
  GUIDED_INTAKE_CONFIRMED_SCOPE_NOT_STORED,
  GUIDED_INTAKE_CONFIRMED_SCOPE_SUMMARY_HEADING,
  GUIDED_INTAKE_STEP2_SUBMIT_DESCRIPTION,
} from "@/lib/guided-intake-copy";
import { SCOPE_BRIEF_INFERRED_LINE_PREFIX } from "@/lib/architecture/architecture-scope-understanding-derive";
import { OPERATOR_LAYOUT, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import type { EvidencePresenceFlags } from "@/lib/evidence-gap-forecast";

import { GuidedIntakeRequestError } from "./GuidedIntakeRequestError";
import { INTAKE_STEPS } from "./guided-intake-steps";

export type SocraticIntakeWizardStepConfirmProps = {
  readonly freeTextIntent: string;
  readonly businessOutcome: string;
  readonly systemName: string;
  readonly guidedIntakeEvidencePresence: EvidencePresenceFlags;
  readonly guidedIntakeAttachmentFileNames?: readonly string[];
  readonly confirmedScopeLines: readonly string[];
  readonly submitError: unknown;
  readonly policyPackCloudMismatch: string | null;
  readonly busy: boolean;
  readonly canSubmit: boolean;
  readonly onBack: () => void;
  readonly onSubmit: () => void | Promise<void>;
};

export function SocraticIntakeWizardStepConfirm({
  freeTextIntent,
  businessOutcome,
  systemName,
  guidedIntakeEvidencePresence,
  guidedIntakeAttachmentFileNames,
  confirmedScopeLines,
  submitError,
  policyPackCloudMismatch,
  busy,
  canSubmit,
  onBack,
  onSubmit,
}: SocraticIntakeWizardStepConfirmProps) {
  const intent = freeTextIntent.trim();
  const intentIsClipped = intent.length > 120;
  const hasInferredScopeLines = confirmedScopeLines.some((line) =>
    line.startsWith(SCOPE_BRIEF_INFERRED_LINE_PREFIX),
  );
  const confirmedScopeHeading = hasInferredScopeLines
    ? GUIDED_INTAKE_CONFIRMED_SCOPE_INFERRED_SUMMARY_HEADING
    : GUIDED_INTAKE_CONFIRMED_SCOPE_SUMMARY_HEADING;

  return (
    <Card data-testid="guided-intake-primary-panel">
      <CardHeader className={OPERATOR_LAYOUT.sectionHeadingStack}>
        <CardTitle>{INTAKE_STEPS[2].cardTitle}</CardTitle>
        <CardDescription>{GUIDED_INTAKE_STEP2_SUBMIT_DESCRIPTION}</CardDescription>
      </CardHeader>
      <CardContent className={OPERATOR_LAYOUT.sectionStack}>
        <ul
          className={cn(
            "m-0 list-disc space-y-2 pl-5 text-neutral-700 dark:text-neutral-300",
            OPERATOR_TYPOGRAPHY.body,
          )}
        >
          <li>
            <InlineMetadataLabel label="Intent preview" />{" "}
            {intent.length > 0
              ? intentIsClipped ? `${graphemePrefix(intent, 120)}…` : intent
              : GUIDED_INTAKE_CONFIRM_INTENT_NOT_STORED_YET}
            {intentIsClipped ? (
              <span className="block text-neutral-600 dark:text-neutral-400">
                The rest of the intent is still on the previous step.
              </span>
            ) : null}
          </li>
          <li>
            <InlineMetadataLabel label="Outcome" />{" "}
            {businessOutcome.trim().length > 0 ? businessOutcome.trim() : GUIDED_INTAKE_CONFIRM_OUTCOME_NOT_STORED_YET}
          </li>
          <li>
            <InlineMetadataLabel label="System" />{" "}
            {systemName.trim().length > 0 ? systemName.trim() : GUIDED_INTAKE_CONFIRM_SYSTEM_NOT_STORED_YET}
          </li>
        </ul>
        <EvidenceGapForecastPanel
          presence={guidedIntakeEvidencePresence}
          attachmentFileNames={guidedIntakeAttachmentFileNames}
          presentation="summary"
        />
        <section className={OPERATOR_LAYOUT.sectionHeadingStack} data-testid="socratic-confirmed-scope-summary">
          <h3 className={cn("m-0 font-semibold", OPERATOR_TYPOGRAPHY.label)}>
            {confirmedScopeHeading}
          </h3>
          {confirmedScopeLines.length > 0 ? (
            <ul
              className={cn(
                "m-0 list-disc space-y-2 pl-5 text-neutral-700 dark:text-neutral-300",
                OPERATOR_TYPOGRAPHY.helper,
              )}
            >
              {confirmedScopeLines.map((line) => (
                <li key={line}>{line}</li>
              ))}
            </ul>
          ) : (
            <p
              className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
              data-testid="guided-intake-confirmed-scope-not-stored"
            >
              {GUIDED_INTAKE_CONFIRMED_SCOPE_NOT_STORED}
            </p>
          )}
        </section>
        {submitError !== null ? <GuidedIntakeRequestError error={submitError} /> : null}
        {policyPackCloudMismatch !== null ? (
          <WizardPolicyPackCloudMismatchCallout detail={policyPackCloudMismatch} />
        ) : null}
      </CardContent>
      <CardFooter className="flex flex-wrap gap-2 border-t border-neutral-200 pt-4 dark:border-neutral-800">
        <Button type="button" variant="outline" disabled={busy} onClick={onBack}>
          Back to questions
        </Button>
        <ReviewStartLoadingButton
          type="button"
          disabled={!canSubmit}
          isLoading={busy}
          idleLabel={BUYER_START_ARCHITECTURE_REVIEW_CTA}
          loadingLabel={REVIEW_START_LOADING_LABEL}
          onClick={() => {
            void onSubmit();
          }}
          data-testid="socratic-submit"
        />
      </CardFooter>
    </Card>
  );
}
