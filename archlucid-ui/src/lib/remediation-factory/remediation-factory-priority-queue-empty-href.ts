import type { EnterpriseCompactEmptyStateProps } from "@/components/EnterpriseCompactEmptyState";
import { REVIEWS_NEW_PATH } from "@/lib/architecture/architecture-routes";
import { CLOUD_CONNECTIONS_PATH } from "@/lib/integrations-nav-paths";
import type { ProductLineId } from "@/lib/product-line/product-line-id";

/** Architecture review intake is blocked for security. Findings for this queue arrive through collection. */
export function remediationFactoryPriorityQueueEmptyForProductLine(
  productLine: ProductLineId,
  state: EnterpriseCompactEmptyStateProps,
): EnterpriseCompactEmptyStateProps {
  if (productLine !== "security") {
    return state;
  }

  const actions = state.actions ?? [];
  const collection = actions.filter((action) => action.href === CLOUD_CONNECTIONS_PATH);

  if (collection.length > 0) {
    return { ...state, actions: collection };
  }

  const next = actions.flatMap((action) => {
    if (action.href !== REVIEWS_NEW_PATH) {
      return [action];
    }

    return [{ ...action, label: "Open collection", href: CLOUD_CONNECTIONS_PATH }];
  });

  return { ...state, actions: next };
}
