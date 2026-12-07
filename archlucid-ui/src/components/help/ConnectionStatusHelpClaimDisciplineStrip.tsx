import { CONNECTION_STATUS_HELP_CLAIM_DISCIPLINE, CONNECTION_STATUS_HELP_CLAIM_DISCIPLINE_HEADING } from "@/lib/connection-status-help-evidence-copy";
import { CONNECTION_STATUS_HELP_CLAIM_HEADING_ID } from "@/lib/connection-status-help-guide-content";
import { DESIGN_TOKENS, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { cn } from "@/lib/utils";

/** Claim-discipline orientation for `/help/connection-status` — header info strip (TB-2092). */
export function ConnectionStatusHelpClaimDisciplineStrip(): React.JSX.Element {
  return (
    <aside
      className={cn(DESIGN_TOKENS.callout.info, "p-3")}
      data-testid="help-connection-status-claim-discipline-strip"
      aria-labelledby={CONNECTION_STATUS_HELP_CLAIM_HEADING_ID}
    >
      <h2
        id={CONNECTION_STATUS_HELP_CLAIM_HEADING_ID}
        className={cn("m-0 text-al-text-primary", OPERATOR_TYPOGRAPHY.cardTitle)}
      >
        {CONNECTION_STATUS_HELP_CLAIM_DISCIPLINE_HEADING}
      </h2>
      <p className={cn("m-0 mt-2", OPERATOR_TYPOGRAPHY.helper)}>{CONNECTION_STATUS_HELP_CLAIM_DISCIPLINE}</p>
    </aside>
  );
}
