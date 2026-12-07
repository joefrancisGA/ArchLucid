"use client";

import { cloudConnectionsHelpClaimDiscipline, CLOUD_CONNECTIONS_HELP_CLAIM_DISCIPLINE_HEADING } from "@/lib/cloud-connections-help-guide-content";
import { CLOUD_CONNECTIONS_HELP_CLAIM_HEADING_ID } from "@/lib/cloud-connections-help-page-copy";
import { DESIGN_TOKENS, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { useProductLine } from "@/components/product-line/ProductLineProvider";
import { cn } from "@/lib/utils";

/** Claim-discipline orientation for `/help/cloud-connections` — header info strip (TB-2092). */
export function CloudConnectionsHelpClaimDisciplineStrip(): React.JSX.Element {
  const { productLine } = useProductLine();

  return (
    <aside
      className={cn(DESIGN_TOKENS.callout.info, "p-3")}
      data-testid="help-cloud-connections-claim-discipline-strip"
      aria-labelledby={CLOUD_CONNECTIONS_HELP_CLAIM_HEADING_ID}
    >
      <h2
        id={CLOUD_CONNECTIONS_HELP_CLAIM_HEADING_ID}
        className={cn("m-0 text-al-text-primary", OPERATOR_TYPOGRAPHY.cardTitle)}
      >
        {CLOUD_CONNECTIONS_HELP_CLAIM_DISCIPLINE_HEADING}
      </h2>
      <p className={cn("m-0 mt-2", OPERATOR_TYPOGRAPHY.helper)}>{cloudConnectionsHelpClaimDiscipline(productLine)}</p>
    </aside>
  );
}
