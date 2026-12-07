"use client";

import Link from "next/link";

import { useProductLine } from "@/components/product-line/ProductLineProvider";
import {
  GOVERNANCE_INFRASTRUCTURE_OVERVIEW_PAGE_TITLE,
  GOVERNANCE_INFRASTRUCTURE_REMEDIATION_PAGE_TITLE,
} from "@/lib/governance/governance-infrastructure-copy";
import { OPERATOR_LINK, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { infrastructureOverviewPathForProductLine } from "@/lib/product-line/securenow-infrastructure-routes";
import { SECURENOW_NAV_LABELS } from "@/lib/product-line/securenow-nav-labels";
import { cn } from "@/lib/utils";

/** Remediation factory breadcrumb (GRE). */
export function RemediationBreadcrumb(): React.JSX.Element {
  const { productLine } = useProductLine();
  const secureNow = productLine === "security";
  const currentLabel = secureNow
    ? SECURENOW_NAV_LABELS["/security/remediation-instances"] ?? GOVERNANCE_INFRASTRUCTURE_REMEDIATION_PAGE_TITLE
    : GOVERNANCE_INFRASTRUCTURE_REMEDIATION_PAGE_TITLE;
  const parentLabel = secureNow
    ? SECURENOW_NAV_LABELS["/"] ?? "Home"
    : GOVERNANCE_INFRASTRUCTURE_OVERVIEW_PAGE_TITLE;
  const parentHref = secureNow ? "/" : infrastructureOverviewPathForProductLine(productLine);

  return (
    <nav aria-label="Breadcrumb" data-testid="infra-remediation-breadcrumb">
      <ol className={cn("m-0 flex flex-wrap items-center gap-1 p-0 list-none", OPERATOR_TYPOGRAPHY.helper)}>
        <li>
          <Link
            href={parentHref}
            className={cn("text-al-link hover:underline", OPERATOR_LINK.inline)}
          >
            {parentLabel}
          </Link>
        </li>
        <li aria-hidden className="text-al-text-secondary">/</li>
        <li className="text-al-text-secondary" aria-current="page">
          {currentLabel}
        </li>
      </ol>
    </nav>
  );
}