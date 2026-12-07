import {
  PROCUREMENT_HELP_CLAIM_DISCIPLINE,
  PROCUREMENT_HELP_CLAIM_DISCIPLINE_HEADING,
  PROCUREMENT_HELP_CLAIM_HEADING_ID,
} from "@/lib/procurement-help-evidence-copy";
import { DESIGN_TOKENS, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { cn } from "@/lib/utils";

/** Claim-discipline orientation for `/help/procurement` — header info strip (TB-2092). */
export function ProcurementHelpClaimDisciplineStrip(): React.JSX.Element {
  return (
    <aside
      className={cn(DESIGN_TOKENS.callout.info, "p-3")}
      data-testid="help-procurement-claim-discipline-strip"
      aria-labelledby={PROCUREMENT_HELP_CLAIM_HEADING_ID}
    >
      <h2
        id={PROCUREMENT_HELP_CLAIM_HEADING_ID}
        className={cn("m-0 text-al-text-primary", OPERATOR_TYPOGRAPHY.cardTitle)}
      >
        {PROCUREMENT_HELP_CLAIM_DISCIPLINE_HEADING}
      </h2>
      <p className={cn("m-0 mt-2", OPERATOR_TYPOGRAPHY.helper)}>{PROCUREMENT_HELP_CLAIM_DISCIPLINE}</p>
    </aside>
  );
}