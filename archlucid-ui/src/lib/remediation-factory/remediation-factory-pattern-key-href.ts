import { remediationPatternsPathForProductLine } from "@/lib/product-line/securenow-remediation-patterns-route";
import type { ProductLineId } from "@/lib/product-line/product-line-id";

/** Remediation pattern keys are registry keys. The insights library reports those keys as not found. */
export function remediationFactoryPatternKeyHref(productLine: ProductLineId, patternKey: string): string {
  // The registry opens by pattern id. This key stays on the queue row.
  void patternKey;

  return remediationPatternsPathForProductLine(productLine);
}
