import {
  SERVICENOW_INTEGRATION_HELP_CLAIM_DISCIPLINE,
  SERVICENOW_INTEGRATION_HELP_CLAIM_DISCIPLINE_HEADING,
} from "@/lib/servicenow-integration-help-evidence-copy";
import { SERVICENOW_INTEGRATION_HELP_CLAIM_HEADING_ID } from "@/lib/servicenow-integration-help-guide-content";
import { DESIGN_TOKENS, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { cn } from "@/lib/utils";

/** Claim-discipline orientation for `/help/servicenow-integration` — header info strip (TB-2092). */
export function ServiceNowIntegrationHelpClaimDisciplineStrip(): React.JSX.Element {
  return (
    <aside
      className={cn(DESIGN_TOKENS.callout.info, "p-3")}
      data-testid="help-servicenow-integration-claim-discipline-strip"
      aria-labelledby={SERVICENOW_INTEGRATION_HELP_CLAIM_HEADING_ID}
    >
      <h2
        id={SERVICENOW_INTEGRATION_HELP_CLAIM_HEADING_ID}
        className={cn("m-0 text-al-text-primary", OPERATOR_TYPOGRAPHY.cardTitle)}
      >
        {SERVICENOW_INTEGRATION_HELP_CLAIM_DISCIPLINE_HEADING}
      </h2>
      <p className={cn("m-0 mt-2", OPERATOR_TYPOGRAPHY.helper)}>{SERVICENOW_INTEGRATION_HELP_CLAIM_DISCIPLINE}</p>
    </aside>
  );
}