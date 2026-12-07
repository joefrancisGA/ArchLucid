import { AUDIT_TRAIL_HELP_CLAIM_DISCIPLINE, AUDIT_TRAIL_HELP_CLAIM_DISCIPLINE_HEADING, AUDIT_TRAIL_HELP_CLAIM_HEADING_ID } from "@/lib/audit-trail-help-evidence-copy";
import { DESIGN_TOKENS, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { cn } from "@/lib/utils";

/** Claim-discipline orientation for `/help/audit-trail` — header info strip (TB-2092). */
export function AuditTrailHelpClaimDisciplineStrip(): React.JSX.Element {
  return (
    <aside
      className={cn(DESIGN_TOKENS.callout.info, "p-3")}
      data-testid="help-audit-trail-claim-discipline-strip"
      aria-labelledby={AUDIT_TRAIL_HELP_CLAIM_HEADING_ID}
    >
      <h2
        id={AUDIT_TRAIL_HELP_CLAIM_HEADING_ID}
        className={cn("m-0 text-al-text-primary", OPERATOR_TYPOGRAPHY.cardTitle)}
      >
        {AUDIT_TRAIL_HELP_CLAIM_DISCIPLINE_HEADING}
      </h2>
      <p className={cn("m-0 mt-2", OPERATOR_TYPOGRAPHY.helper)}>{AUDIT_TRAIL_HELP_CLAIM_DISCIPLINE}</p>
    </aside>
  );
}
