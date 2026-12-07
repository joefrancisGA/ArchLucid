import { CONNECT_AZURE_SECURELY_CLAIM_DISCIPLINE, CONNECT_AZURE_SECURELY_CLAIM_DISCIPLINE_HEADING, CONNECT_AZURE_SECURELY_CLAIM_HEADING_ID } from "@/lib/connect-azure-securely-help-content";
import { DESIGN_TOKENS, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { cn } from "@/lib/utils";

/** Claim-discipline orientation for `/help/cloud-connections/azure` — header info strip (TB-2092). */
export function ConnectAzureSecurelyHelpClaimDisciplineStrip(): React.JSX.Element {
  return (
    <aside
      className={cn(DESIGN_TOKENS.callout.info, "p-3")}
      data-testid="help-connect-azure-securely-claim-discipline-strip"
      aria-labelledby={CONNECT_AZURE_SECURELY_CLAIM_HEADING_ID}
    >
      <h2
        id={CONNECT_AZURE_SECURELY_CLAIM_HEADING_ID}
        className={cn("m-0 text-al-text-primary", OPERATOR_TYPOGRAPHY.cardTitle)}
      >
        {CONNECT_AZURE_SECURELY_CLAIM_DISCIPLINE_HEADING}
      </h2>
      <p className={cn("m-0 mt-2", OPERATOR_TYPOGRAPHY.helper)}>{CONNECT_AZURE_SECURELY_CLAIM_DISCIPLINE}</p>
    </aside>
  );
}
