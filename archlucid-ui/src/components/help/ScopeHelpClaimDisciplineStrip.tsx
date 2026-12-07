import {
  SCOPE_HELP_CLAIM_DISCIPLINE,
  SCOPE_HELP_CLAIM_DISCIPLINE_HEADING,
  SCOPE_HELP_CLAIM_HEADING_ID,
} from "@/lib/scope-help-evidence-copy";
import { DESIGN_TOKENS, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { cn } from "@/lib/utils";

/** Claim-discipline orientation for `/help/scope` — header info strip (TB-2092). */
export function ScopeHelpClaimDisciplineStrip(): React.JSX.Element {
  return (
    <aside
      className={cn(DESIGN_TOKENS.callout.info, "p-3")}
      data-testid="help-scope-claim-discipline-strip"
      aria-labelledby={SCOPE_HELP_CLAIM_HEADING_ID}
    >
      <h2
        id={SCOPE_HELP_CLAIM_HEADING_ID}
        className={cn("m-0 text-al-text-primary", OPERATOR_TYPOGRAPHY.cardTitle)}
      >
        {SCOPE_HELP_CLAIM_DISCIPLINE_HEADING}
      </h2>
      <p className={cn("m-0 mt-2", OPERATOR_TYPOGRAPHY.helper)}>{SCOPE_HELP_CLAIM_DISCIPLINE}</p>
    </aside>
  );
}