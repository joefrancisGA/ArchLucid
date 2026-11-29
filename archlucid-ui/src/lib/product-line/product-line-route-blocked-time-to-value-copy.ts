import type { ProductLineId } from "@/lib/product-line/product-line-id";

export const PRODUCT_LINE_ROUTE_BLOCKED_SECURENOW_TIME_TO_VALUE_LINE =
  "SecureNow time-to-value starts after a successful Reader capture on cloud connections — not by opening an architecture-only destination." as const;

export const PRODUCT_LINE_ROUTE_BLOCKED_ARCHITECTURE_TIME_TO_VALUE_LINE =
  "ArchLucid time-to-value starts after evidence and finalize on a tenant review — not by switching shells alone." as const;

export function resolveProductLineRouteBlockedTimeToValueLine(input: {
  readonly activeProductLine: ProductLineId;
}): string {
  if (input.activeProductLine === "security") {
    return PRODUCT_LINE_ROUTE_BLOCKED_SECURENOW_TIME_TO_VALUE_LINE;
  }

  return PRODUCT_LINE_ROUTE_BLOCKED_ARCHITECTURE_TIME_TO_VALUE_LINE;
}
