import { DESIGN_TOKENS, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import {
  POLICY_PACK_DELTA_DEMO_HELP_CLAIM_DISCIPLINE,
  POLICY_PACK_DELTA_DEMO_HELP_CLAIM_DISCIPLINE_HEADING,
  POLICY_PACK_DELTA_DEMO_HELP_CLAIM_HEADING_ID,
} from "@/lib/policy/policy-pack-delta-demo-help-guide-content";
import { cn } from "@/lib/utils";

/** Claim-discipline orientation for `/help/policy-pack-delta-demo` — header info strip (TB-2092). */
export function PolicyPackDeltaDemoHelpClaimDisciplineStrip(): React.JSX.Element {
  return (
    <aside
      className={cn(DESIGN_TOKENS.callout.info, "p-3")}
      data-testid="help-policy-pack-delta-demo-claim-discipline-strip"
      aria-labelledby={POLICY_PACK_DELTA_DEMO_HELP_CLAIM_HEADING_ID}
    >
      <h2
        id={POLICY_PACK_DELTA_DEMO_HELP_CLAIM_HEADING_ID}
        className={cn("m-0 text-al-text-primary", OPERATOR_TYPOGRAPHY.cardTitle)}
      >
        {POLICY_PACK_DELTA_DEMO_HELP_CLAIM_DISCIPLINE_HEADING}
      </h2>
      <p className={cn("m-0 mt-2", OPERATOR_TYPOGRAPHY.helper)}>{POLICY_PACK_DELTA_DEMO_HELP_CLAIM_DISCIPLINE}</p>
    </aside>
  );
}