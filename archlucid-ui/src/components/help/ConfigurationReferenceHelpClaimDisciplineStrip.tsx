import { CONFIGURATION_REFERENCE_HELP_CLAIM_DISCIPLINE, CONFIGURATION_REFERENCE_HELP_CLAIM_DISCIPLINE_HEADING, CONFIGURATION_REFERENCE_HELP_CLAIM_HEADING_ID } from "@/lib/configuration-reference-help-guide-content";
import { DESIGN_TOKENS, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { cn } from "@/lib/utils";

/** Claim-discipline orientation for `/help/configuration-reference` — header info strip (TB-2092). */
export function ConfigurationReferenceHelpClaimDisciplineStrip(): React.JSX.Element {
  return (
    <aside
      className={cn(DESIGN_TOKENS.callout.info, "p-3")}
      data-testid="help-configuration-reference-claim-discipline-strip"
      aria-labelledby={CONFIGURATION_REFERENCE_HELP_CLAIM_HEADING_ID}
    >
      <h2
        id={CONFIGURATION_REFERENCE_HELP_CLAIM_HEADING_ID}
        className={cn("m-0 text-al-text-primary", OPERATOR_TYPOGRAPHY.cardTitle)}
      >
        {CONFIGURATION_REFERENCE_HELP_CLAIM_DISCIPLINE_HEADING}
      </h2>
      <p className={cn("m-0 mt-2", OPERATOR_TYPOGRAPHY.helper)}>{CONFIGURATION_REFERENCE_HELP_CLAIM_DISCIPLINE}</p>
    </aside>
  );
}
