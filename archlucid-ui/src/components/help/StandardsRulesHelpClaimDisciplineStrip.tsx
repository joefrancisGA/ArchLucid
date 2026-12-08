import {
  STANDARDS_RULES_HELP_CLAIM_DISCIPLINE,
  STANDARDS_RULES_HELP_CLAIM_DISCIPLINE_HEADING,
} from "@/lib/standards-rules-help-evidence-copy";
import { STANDARDS_RULES_HELP_CLAIM_HEADING_ID } from "@/lib/standards-rules-help-guide-content";
import { DESIGN_TOKENS, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { cn } from "@/lib/utils";

/** Claim-discipline orientation for `/help/standards-and-rules` — header info strip (TB-2092). */
export function StandardsRulesHelpClaimDisciplineStrip(): React.JSX.Element {
  return (
    <aside
      className={cn(DESIGN_TOKENS.callout.info, "p-3")}
      data-testid="help-standards-rules-claim-discipline-strip"
      aria-labelledby={STANDARDS_RULES_HELP_CLAIM_HEADING_ID}
    >
      <h2
        id={STANDARDS_RULES_HELP_CLAIM_HEADING_ID}
        className={cn("m-0 text-al-text-primary", OPERATOR_TYPOGRAPHY.cardTitle)}
      >
        {STANDARDS_RULES_HELP_CLAIM_DISCIPLINE_HEADING}
      </h2>
      <p className={cn("m-0 mt-2", OPERATOR_TYPOGRAPHY.helper)}>{STANDARDS_RULES_HELP_CLAIM_DISCIPLINE}</p>
    </aside>
  );
}