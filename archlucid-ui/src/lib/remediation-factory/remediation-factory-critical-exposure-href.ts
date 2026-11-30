import { buildGovernanceFindingsQueueHref } from "@/lib/metric-count-presentation";
import type { ProductLineId } from "@/lib/product-line/product-line-id";
import { remapGovernanceOperatorHref } from "@/lib/product-line/securenow-compliance-routes";

/** Critical exposure opens the findings queue for this product line, filtered to critical and error severity. */
export function remediationFactoryCriticalExposureHref(productLine: ProductLineId): string {
  return remapGovernanceOperatorHref(
    buildGovernanceFindingsQueueHref({ filter: "critical-error" }),
    productLine,
  );
}
