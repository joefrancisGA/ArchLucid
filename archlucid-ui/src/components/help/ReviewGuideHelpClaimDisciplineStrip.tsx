import { REVIEW_GUIDE_HELP_CLAIM_DISCIPLINE } from "@/lib/review-guide-help-guide-content";
import {
  REVIEW_GUIDE_HELP_CLAIM_DISCIPLINE_HEADING,
  REVIEW_GUIDE_HELP_CLAIM_HEADING_ID,
} from "@/lib/review-guide-help-evidence-copy";
import { DESIGN_TOKENS, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { cn } from "@/lib/utils";

/** Claim-discipline orientation for `/help/review-guide` — header info strip (TB-2092). */
export function ReviewGuideHelpClaimDisciplineStrip(): React.JSX.Element {
  return (
    <aside
      className={cn(DESIGN_TOKENS.callout.info, "p-3")}
      data-testid="help-review-guide-claim-discipline-strip"
      aria-labelledby={REVIEW_GUIDE_HELP_CLAIM_HEADING_ID}
    >
      <h2
        id={REVIEW_GUIDE_HELP_CLAIM_HEADING_ID}
        className={cn("m-0 text-al-text-primary", OPERATOR_TYPOGRAPHY.cardTitle)}
      >
        {REVIEW_GUIDE_HELP_CLAIM_DISCIPLINE_HEADING}
      </h2>
      <p className={cn("m-0 mt-2", OPERATOR_TYPOGRAPHY.helper)}>{REVIEW_GUIDE_HELP_CLAIM_DISCIPLINE}</p>
    </aside>
  );
}