import { buildGovernanceFindingsQueueHref } from "@/lib/metric-count-presentation";
import type { ProductLineId } from "@/lib/product-line/product-line-id";
import { remapGovernanceOperatorHref } from "@/lib/product-line/securenow-compliance-routes";

/** The open-findings figure counts the workspace. Assigned-to-me is only that operator's queue. */
export function remediationFactoryOpenFindingsHref(productLine: ProductLineId): string {
  return remapGovernanceOperatorHref(
    buildGovernanceFindingsQueueHref({ filter: "open" }),
    productLine,
  );
}
