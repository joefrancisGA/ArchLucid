import { AZURE_BOARDS_HELP_CLAIM_DISCIPLINE, AZURE_BOARDS_HELP_CLAIM_DISCIPLINE_HEADING } from "@/lib/azure-boards-help-evidence-copy";
import { AZURE_BOARDS_HELP_CLAIM_HEADING_ID } from "@/lib/azure-boards-help-page-copy";
import { DESIGN_TOKENS, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { cn } from "@/lib/utils";

/** Claim-discipline orientation for `/help/azure-boards` — header info strip (TB-2092). */
export function AzureBoardsHelpClaimDisciplineStrip(): React.JSX.Element {
  return (
    <aside
      className={cn(DESIGN_TOKENS.callout.info, "p-3")}
      data-testid="help-azure-boards-claim-discipline-strip"
      aria-labelledby={AZURE_BOARDS_HELP_CLAIM_HEADING_ID}
    >
      <h2
        id={AZURE_BOARDS_HELP_CLAIM_HEADING_ID}
        className={cn("m-0 text-al-text-primary", OPERATOR_TYPOGRAPHY.cardTitle)}
      >
        {AZURE_BOARDS_HELP_CLAIM_DISCIPLINE_HEADING}
      </h2>
      <p className={cn("m-0 mt-2", OPERATOR_TYPOGRAPHY.helper)}>{AZURE_BOARDS_HELP_CLAIM_DISCIPLINE}</p>
    </aside>
  );
}
