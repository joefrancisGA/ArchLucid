import { ARCHITECTURE_DRAFTS_HELP_CLAIM_DISCIPLINE, ARCHITECTURE_DRAFTS_HELP_CLAIM_DISCIPLINE_HEADING } from "@/lib/architecture-drafts-help-evidence-copy";
import { ARCHITECTURE_DRAFTS_HELP_CLAIM_HEADING_ID } from "@/lib/architecture-drafts-help-guide-content";
import { DESIGN_TOKENS, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { cn } from "@/lib/utils";

/** Claim-discipline orientation for `/help/architecture-drafts` — header info strip (TB-2092). */
export function ArchitectureDraftsHelpClaimDisciplineStrip(): React.JSX.Element {
  return (
    <aside
      className={cn(DESIGN_TOKENS.callout.info, "p-3")}
      data-testid="help-architecture-drafts-claim-discipline-strip"
      aria-labelledby={ARCHITECTURE_DRAFTS_HELP_CLAIM_HEADING_ID}
    >
      <h2
        id={ARCHITECTURE_DRAFTS_HELP_CLAIM_HEADING_ID}
        className={cn("m-0 text-al-text-primary", OPERATOR_TYPOGRAPHY.cardTitle)}
      >
        {ARCHITECTURE_DRAFTS_HELP_CLAIM_DISCIPLINE_HEADING}
      </h2>
      <p className={cn("m-0 mt-2", OPERATOR_TYPOGRAPHY.helper)}>{ARCHITECTURE_DRAFTS_HELP_CLAIM_DISCIPLINE}</p>
    </aside>
  );
}
