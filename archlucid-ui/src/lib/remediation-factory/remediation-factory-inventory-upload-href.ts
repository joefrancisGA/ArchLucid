import type { EnterpriseCompactEmptyStateProps } from "@/components/EnterpriseCompactEmptyState";
import { extractUploadSettingsPathForProductLine } from "@/lib/extract-upload-settings-route";
import type { ProductLineId } from "@/lib/product-line/product-line-id";

/** The governance extract-upload page is security-only. Architecture intake is administration extract-upload. */
export function remediationFactoryRankedPathsEmptyForProductLine(
  productLine: ProductLineId,
  state: EnterpriseCompactEmptyStateProps,
): EnterpriseCompactEmptyStateProps {
  if (productLine !== "architecture") {
    return state;
  }

  const href = extractUploadSettingsPathForProductLine(productLine);

  return {
    ...state,
    actions: state.actions?.map((action) =>
      action.label === "Upload inventory" ? { ...action, href } : action,
    ),
  };
}
