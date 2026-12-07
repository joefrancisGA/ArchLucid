import {
  TEAMS_INTEGRATION_HELP_CLAIM_DISCIPLINE,
  TEAMS_INTEGRATION_HELP_CLAIM_DISCIPLINE_HEADING,
} from "@/lib/teams-integration-help-evidence-copy";
import { TEAMS_INTEGRATION_HELP_CLAIM_HEADING_ID } from "@/lib/teams-integration-help-guide-content";
import { DESIGN_TOKENS, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { cn } from "@/lib/utils";

/** Claim-discipline orientation for `/help/teams-integration` — header info strip (TB-2092). */
export function TeamsIntegrationHelpClaimDisciplineStrip(): React.JSX.Element {
  return (
    <aside
      className={cn(DESIGN_TOKENS.callout.info, "p-3")}
      data-testid="help-teams-integration-claim-discipline-strip"
      aria-labelledby={TEAMS_INTEGRATION_HELP_CLAIM_HEADING_ID}
    >
      <h2
        id={TEAMS_INTEGRATION_HELP_CLAIM_HEADING_ID}
        className={cn("m-0 text-al-text-primary", OPERATOR_TYPOGRAPHY.cardTitle)}
      >
        {TEAMS_INTEGRATION_HELP_CLAIM_DISCIPLINE_HEADING}
      </h2>
      <p className={cn("m-0 mt-2", OPERATOR_TYPOGRAPHY.helper)}>{TEAMS_INTEGRATION_HELP_CLAIM_DISCIPLINE}</p>
    </aside>
  );
}