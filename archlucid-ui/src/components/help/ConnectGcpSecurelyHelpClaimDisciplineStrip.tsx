import { CONNECT_GCP_SECURELY_CLAIM_DISCIPLINE, CONNECT_GCP_SECURELY_CLAIM_DISCIPLINE_HEADING, CONNECT_GCP_SECURELY_CLAIM_HEADING_ID } from "@/lib/connect-gcp-securely-help-evidence-copy";
import { DESIGN_TOKENS, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { cn } from "@/lib/utils";

/** Claim-discipline orientation for `/help/cloud-connections/gcp` — header info strip (TB-2092). */
export function ConnectGcpSecurelyHelpClaimDisciplineStrip(): React.JSX.Element {
  return (
    <aside
      className={cn(DESIGN_TOKENS.callout.info, "p-3")}
      data-testid="help-connect-gcp-securely-claim-discipline-strip"
      aria-labelledby={CONNECT_GCP_SECURELY_CLAIM_HEADING_ID}
    >
      <h2
        id={CONNECT_GCP_SECURELY_CLAIM_HEADING_ID}
        className={cn("m-0 text-al-text-primary", OPERATOR_TYPOGRAPHY.cardTitle)}
      >
        {CONNECT_GCP_SECURELY_CLAIM_DISCIPLINE_HEADING}
      </h2>
      <p className={cn("m-0 mt-2", OPERATOR_TYPOGRAPHY.helper)}>{CONNECT_GCP_SECURELY_CLAIM_DISCIPLINE}</p>
    </aside>
  );
}
