import Link from "next/link";

import { OperatorPageContainer } from "@/components/operator/OperatorPageContainer";
import { OperatorPageHeader } from "@/components/operator/OperatorPageHeader";
import { OPERATOR_LINK, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { SecureNowAdminPartialCaptureStrip } from "@/components/product-line/SecureNowAdminPartialCaptureStrip";
import { SecureNowAdminSecondCapturePathDeltaStrip } from "@/components/product-line/SecureNowAdminSecondCapturePathDeltaStrip";
import { SecureNowBetaSkuContentsSection } from "@/components/product-line/SecureNowBetaSkuContentsSection";
import { SecureNowFixtureWorkspaceNotEntitlementLine } from "@/components/product-line/SecureNowFixtureWorkspaceNotEntitlementLine";
import { SecureNowPilotSpineAcceleratorIndex } from "@/components/product-line/SecureNowPilotSpineAcceleratorIndex";
import { SecureNowFirstHourCollectionAgentNextStep } from "@/components/product-line/SecureNowFirstHourCollectionAgentNextStep";
import { SecureNowFirstHourCollectionSetupSection } from "@/components/product-line/SecureNowFirstHourCollectionSetupSection";
import { SecureNowTimeToValueNextStepAuto } from "@/components/product-line/SecureNowTimeToValueNextStepAuto";
import { SecureNowMarketabilityBuyerPathAuto } from "@/components/product-line/SecureNowMarketabilityBuyerPathAuto";
import { SecureNowAgentReadinessSubstrateAuto } from "@/components/product-line/SecureNowAgentReadinessSubstrateAuto";
import { SecureNowCuttingEdgeSubstrateAuto } from "@/components/product-line/SecureNowCuttingEdgeSubstrateAuto";
import { SecureNowFirstHourMarketingSkuBand } from "@/components/product-line/SecureNowFirstHourMarketingSkuBand";
import { SECURENOW_PILOT_SPINE_PATH } from "@/lib/product-line/securenow-pilot-spine-copy";
import {
  SECURENOW_FIRST_HOUR_GUARDRAIL,
  SECURENOW_FIRST_HOUR_HEADING,
  SECURENOW_FIRST_HOUR_LEAD,
  SECURENOW_FIRST_HOUR_STEPS,
  SECURENOW_FIRST_HOUR_TERMS,
  SECURENOW_FIRST_USEFUL_ANSWER_BODY,
  SECURENOW_FIRST_USEFUL_ANSWER_DIAGRAMS_PATH,
  SECURENOW_FIRST_USEFUL_ANSWER_HEADING,
} from "@/lib/product-line/securenow-first-hour-copy";
import { cn } from "@/lib/utils";

export function SecureNowFirstHourPageView(): React.JSX.Element {
  return (
    <OperatorPageContainer variant="full" data-testid="securenow-first-hour-page">
      <OperatorPageHeader
        title={SECURENOW_FIRST_HOUR_HEADING}
        subtitle={SECURENOW_FIRST_HOUR_LEAD}
        claimDiscipline={SECURENOW_FIRST_HOUR_GUARDRAIL}
        claimDisciplineTestId="securenow-first-hour-claim-discipline"
        titleTestId="securenow-first-hour-heading"
        subtitleTestId="securenow-first-hour-lead"
      />

      <div className="mt-6 max-w-3xl space-y-6">
        <SecureNowAdminPartialCaptureStrip
          testId="securenow-first-hour-partial-capture"
          cloudConnectionsTestId="securenow-first-hour-partial-capture-cloud-connections"
          extractUploadTestId="securenow-first-hour-partial-capture-extract-upload"
        />
        <SecureNowTimeToValueNextStepAuto
          testId="securenow-first-hour-time-to-value-next-step"
          cloudConnectionsTestId="securenow-first-hour-time-to-value-cloud-connections"
          extractUploadTestId="securenow-first-hour-time-to-value-extract-upload"
        />
        <SecureNowCuttingEdgeSubstrateAuto testId="securenow-first-hour-cutting-edge-substrate" />
        <SecureNowAgentReadinessSubstrateAuto testId="securenow-first-hour-agent-readiness-substrate" />
        <SecureNowMarketabilityBuyerPathAuto testId="securenow-first-hour-marketability-buyer-path" />
        <SecureNowAdminSecondCapturePathDeltaStrip testIdPrefix="securenow-first-hour" />
        <SecureNowFirstHourMarketingSkuBand />
        <SecureNowFirstHourCollectionSetupSection />
        <SecureNowFirstHourCollectionAgentNextStep />

        <section aria-labelledby="securenow-first-hour-steps-heading" className="space-y-2">
          <h2 id="securenow-first-hour-steps-heading" className={OPERATOR_TYPOGRAPHY.cardTitle}>
            Four steps
          </h2>
          <ol className="list-decimal space-y-3 pl-5">
            {SECURENOW_FIRST_HOUR_STEPS.map((step) => (
              <li
                key={step.title}
                id={
                  step.title === "3 — Advisory cut point"
                    ? "path-inspect"
                    : step.title === "4 — Stop"
                      ? "stop"
                      : undefined
                }
                className={OPERATOR_TYPOGRAPHY.body}
              >
                <span className="font-medium">{step.title}</span>
                <span> — {step.body}</span>
                {step.href ? (
                  <>
                    {" "}
                    <Link className={OPERATOR_LINK.inline} href={step.href}>
                      Open in product
                    </Link>
                  </>
                ) : null}
              </li>
            ))}
          </ol>
        </section>

        <section
          id="first-useful-answer"
          data-testid="securenow-first-useful-answer"
          aria-labelledby="securenow-first-useful-answer-heading"
          className="space-y-2"
        >
          <h2 id="securenow-first-useful-answer-heading" className={OPERATOR_TYPOGRAPHY.cardTitle}>
            {SECURENOW_FIRST_USEFUL_ANSWER_HEADING}
          </h2>
          <p className={OPERATOR_TYPOGRAPHY.body}>{SECURENOW_FIRST_USEFUL_ANSWER_BODY}</p>
          <p className={OPERATOR_TYPOGRAPHY.body}>
            <Link className={OPERATOR_LINK.inline} href={SECURENOW_FIRST_USEFUL_ANSWER_DIAGRAMS_PATH}>
              Open question queue
            </Link>
          </p>
        </section>

        <section aria-labelledby="securenow-first-hour-terms-heading" className="space-y-2">
          <h2 id="securenow-first-hour-terms-heading" className={OPERATOR_TYPOGRAPHY.cardTitle}>
            Terms in one place
          </h2>
          <ul className="list-disc space-y-2 pl-5">
            {SECURENOW_FIRST_HOUR_TERMS.map((term) => (
              <li key={term} className={OPERATOR_TYPOGRAPHY.body}>
                {term}
              </li>
            ))}
          </ul>
        </section>

        <SecureNowBetaSkuContentsSection />
        <SecureNowFixtureWorkspaceNotEntitlementLine />

        <SecureNowPilotSpineAcceleratorIndex />

        <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)} data-testid="securenow-first-hour-sources">
          <span className="font-medium text-al-text-primary">Sources:</span> Internal first-hour checklist and collection
          recovery links — Reader capture still required; first useful answer is not a timed SLA.
        </p>

        <p className={OPERATOR_TYPOGRAPHY.body}>
          <Link className={OPERATOR_LINK.inline} href={SECURENOW_PILOT_SPINE_PATH}>
            Six-beat pilot walkthrough
          </Link>
          {" · "}
          <Link className={OPERATOR_LINK.inline} href="/administration">
            Administration hub
          </Link>
          {" · "}
          <Link className={OPERATOR_LINK.inline} href="/">
            Home
          </Link>
        </p>
      </div>
    </OperatorPageContainer>
  );
}
