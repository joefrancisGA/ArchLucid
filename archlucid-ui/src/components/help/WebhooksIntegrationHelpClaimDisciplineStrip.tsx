import {
  WEBHOOKS_INTEGRATION_HELP_CLAIM_DISCIPLINE,
  WEBHOOKS_INTEGRATION_HELP_CLAIM_DISCIPLINE_HEADING,
} from "@/lib/webhooks-integration-help-evidence-copy";
import { WEBHOOKS_INTEGRATION_HELP_CLAIM_HEADING_ID } from "@/lib/webhooks-integration-help-guide-content";
import { DESIGN_TOKENS, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { cn } from "@/lib/utils";

/** Claim-discipline orientation for `/help/webhooks-integration` — header info strip (TB-2092). */
export function WebhooksIntegrationHelpClaimDisciplineStrip(): React.JSX.Element {
  return (
    <aside
      className={cn(DESIGN_TOKENS.callout.info, "p-3")}
      data-testid="help-webhooks-integration-claim-discipline-strip"
      aria-labelledby={WEBHOOKS_INTEGRATION_HELP_CLAIM_HEADING_ID}
    >
      <h2
        id={WEBHOOKS_INTEGRATION_HELP_CLAIM_HEADING_ID}
        className={cn("m-0 text-al-text-primary", OPERATOR_TYPOGRAPHY.cardTitle)}
      >
        {WEBHOOKS_INTEGRATION_HELP_CLAIM_DISCIPLINE_HEADING}
      </h2>
      <p className={cn("m-0 mt-2", OPERATOR_TYPOGRAPHY.helper)}>{WEBHOOKS_INTEGRATION_HELP_CLAIM_DISCIPLINE}</p>
    </aside>
  );
}