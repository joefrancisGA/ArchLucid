import {
  SPONSOR_SUMMARY_HELP_CLAIM_DISCIPLINE,
  SPONSOR_SUMMARY_HELP_CLAIM_DISCIPLINE_HEADING,
  SPONSOR_SUMMARY_HELP_CLAIM_HEADING_ID,
} from "@/lib/sponsor/sponsor-report-help-evidence-copy";
import { DESIGN_TOKENS, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { cn } from "@/lib/utils";

/** Claim-discipline orientation for `/help/sponsor-report` — header info strip (TB-2092). */
export function SponsorSummaryHelpClaimDisciplineStrip(): React.JSX.Element {
  return (
    <aside
      className={cn(DESIGN_TOKENS.callout.info, "p-3")}
      data-testid="help-sponsor-report-claim-discipline-strip"
      aria-labelledby={SPONSOR_SUMMARY_HELP_CLAIM_HEADING_ID}
    >
      <h2
        id={SPONSOR_SUMMARY_HELP_CLAIM_HEADING_ID}
        className={cn("m-0 text-al-text-primary", OPERATOR_TYPOGRAPHY.cardTitle)}
      >
        {SPONSOR_SUMMARY_HELP_CLAIM_DISCIPLINE_HEADING}
      </h2>
      <p className={cn("m-0 mt-2", OPERATOR_TYPOGRAPHY.helper)}>{SPONSOR_SUMMARY_HELP_CLAIM_DISCIPLINE}</p>
    </aside>
  );
}