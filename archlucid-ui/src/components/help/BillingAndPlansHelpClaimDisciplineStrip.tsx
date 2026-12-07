import { BILLING_AND_PLANS_HELP_CLAIM_DISCIPLINE, BILLING_AND_PLANS_HELP_CLAIM_DISCIPLINE_HEADING, BILLING_AND_PLANS_HELP_CLAIM_HEADING_ID } from "@/lib/billing-and-plans-help-evidence-copy";
import { DESIGN_TOKENS, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { cn } from "@/lib/utils";

/** Claim-discipline orientation for `/help/billing-and-plans` — header info strip (TB-2092). */
export function BillingAndPlansHelpClaimDisciplineStrip(): React.JSX.Element {
  return (
    <aside
      className={cn(DESIGN_TOKENS.callout.info, "p-3")}
      data-testid="help-billing-claim-discipline-strip"
      aria-labelledby={BILLING_AND_PLANS_HELP_CLAIM_HEADING_ID}
    >
      <h2
        id={BILLING_AND_PLANS_HELP_CLAIM_HEADING_ID}
        className={cn("m-0 text-al-text-primary", OPERATOR_TYPOGRAPHY.cardTitle)}
      >
        {BILLING_AND_PLANS_HELP_CLAIM_DISCIPLINE_HEADING}
      </h2>
      <p className={cn("m-0 mt-2", OPERATOR_TYPOGRAPHY.helper)}>{BILLING_AND_PLANS_HELP_CLAIM_DISCIPLINE}</p>
    </aside>
  );
}
