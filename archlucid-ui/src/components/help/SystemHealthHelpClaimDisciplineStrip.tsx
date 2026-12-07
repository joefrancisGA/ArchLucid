import {
  SYSTEM_HEALTH_HELP_CLAIM_DISCIPLINE,
  SYSTEM_HEALTH_HELP_CLAIM_DISCIPLINE_HEADING,
} from "@/lib/system-health-help-evidence-copy";
import { SYSTEM_HEALTH_HELP_CLAIM_HEADING_ID } from "@/lib/system-health-help-guide-content";
import { DESIGN_TOKENS, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { cn } from "@/lib/utils";

/** Claim-discipline orientation for `/help/system-health` — header info strip (TB-2092). */
export function SystemHealthHelpClaimDisciplineStrip(): React.JSX.Element {
  return (
    <aside
      className={cn(DESIGN_TOKENS.callout.info, "p-3")}
      data-testid="help-system-health-claim-discipline-strip"
      aria-labelledby={SYSTEM_HEALTH_HELP_CLAIM_HEADING_ID}
    >
      <h2
        id={SYSTEM_HEALTH_HELP_CLAIM_HEADING_ID}
        className={cn("m-0 text-al-text-primary", OPERATOR_TYPOGRAPHY.cardTitle)}
      >
        {SYSTEM_HEALTH_HELP_CLAIM_DISCIPLINE_HEADING}
      </h2>
      <p className={cn("m-0 mt-2", OPERATOR_TYPOGRAPHY.helper)}>{SYSTEM_HEALTH_HELP_CLAIM_DISCIPLINE}</p>
    </aside>
  );
}