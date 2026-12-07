import { API_KEYS_HELP_CLAIM_DISCIPLINE, API_KEYS_HELP_CLAIM_DISCIPLINE_HEADING } from "@/lib/api-keys-help-evidence-copy";
import { API_KEYS_HELP_CLAIM_HEADING_ID } from "@/lib/api-keys-help-guide-content";
import { DESIGN_TOKENS, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { cn } from "@/lib/utils";

/** Claim-discipline orientation for `/help/api-keys` — header info strip (TB-2092). */
export function ApiKeysHelpClaimDisciplineStrip(): React.JSX.Element {
  return (
    <aside
      className={cn(DESIGN_TOKENS.callout.info, "p-3")}
      data-testid="help-api-keys-claim-discipline-strip"
      aria-labelledby={API_KEYS_HELP_CLAIM_HEADING_ID}
    >
      <h2
        id={API_KEYS_HELP_CLAIM_HEADING_ID}
        className={cn("m-0 text-al-text-primary", OPERATOR_TYPOGRAPHY.cardTitle)}
      >
        {API_KEYS_HELP_CLAIM_DISCIPLINE_HEADING}
      </h2>
      <p className={cn("m-0 mt-2", OPERATOR_TYPOGRAPHY.helper)}>{API_KEYS_HELP_CLAIM_DISCIPLINE}</p>
    </aside>
  );
}
