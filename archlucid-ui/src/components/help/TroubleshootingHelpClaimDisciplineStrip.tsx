import {
  TROUBLESHOOTING_HELP_CLAIM_DISCIPLINE,
  TROUBLESHOOTING_HELP_CLAIM_DISCIPLINE_HEADING,
  TROUBLESHOOTING_HELP_CLAIM_HEADING_ID,
} from "@/lib/troubleshooting-help-evidence-copy";
import { DESIGN_TOKENS, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { cn } from "@/lib/utils";

/** Claim-discipline orientation for `/help/troubleshooting` — header info strip (TB-2092). */
export function TroubleshootingHelpClaimDisciplineStrip(): React.JSX.Element {
  return (
    <aside
      className={cn(DESIGN_TOKENS.callout.info, "p-3")}
      data-testid="help-troubleshooting-claim-discipline-strip"
      aria-labelledby={TROUBLESHOOTING_HELP_CLAIM_HEADING_ID}
    >
      <h2
        id={TROUBLESHOOTING_HELP_CLAIM_HEADING_ID}
        className={cn("m-0 text-al-text-primary", OPERATOR_TYPOGRAPHY.cardTitle)}
      >
        {TROUBLESHOOTING_HELP_CLAIM_DISCIPLINE_HEADING}
      </h2>
      <p className={cn("m-0 mt-2", OPERATOR_TYPOGRAPHY.helper)}>{TROUBLESHOOTING_HELP_CLAIM_DISCIPLINE}</p>
    </aside>
  );
}