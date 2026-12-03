"use client";

import type { ReactNode } from "react";
import dynamic from "next/dynamic";
import Link from "next/link";

import { OperatorPageContainer } from "@/components/operator/OperatorPageContainer";
import { OperatorPageHeader } from "@/components/operator/OperatorPageHeader";
import { ProductLineHomeJobChooser } from "@/components/product-line/ProductLineHomeJobChooser";
import { useProductLine } from "@/components/product-line/ProductLineProvider";
import { OPERATOR_LAYOUT, OPERATOR_LINK } from "@/lib/design-tokens";
import { secureNowEditionShowsProductLineSwitch } from "@/lib/editions/lock-product-line-for-securenow-edition";
import { INTERNAL_PRODUCT_LINE_PATH } from "@/lib/product-line/product-line-catalog";
import {
  ARCHITECTURE_HOME_SECURITY_ENV_HINT_BODY,
  ARCHITECTURE_HOME_SECURITY_ENV_HINT_TITLE,
  PRODUCT_LINE_OPEN_INTERNAL_LINK_LABEL,
} from "@/lib/product-line/product-line-copy";

// The architecture branch of / never renders the SecureNow overview. Keep the
// overview separately loadable without disabling SSR on the SecureNow branch.
const SecureNowHome = dynamic(
  () => import("@/app/(operator)/governance/infrastructure/_sections/InfrastructureOverviewClient")
    .then((module) => module.InfrastructureOverviewClient),
  { loading: () => <p role="status" className="px-4 py-4">Loading SecureNow overview…</p> },
);

export function ProductLineHomeSwitch(props: { readonly architectureHome?: ReactNode }): React.JSX.Element {
  const { productLine, setProductLine } = useProductLine();
  // SecureNow does not review architectures. Offer that job only when this process hosts the architecture home.
  const architectureReviewAvailable = props.architectureHome !== undefined;
  const showProductLineSwitch = secureNowEditionShowsProductLineSwitch();

  if (productLine === "security") {
    return (
      <>
        {architectureReviewAvailable && showProductLineSwitch ? (
          <ProductLineHomeJobChooser
            selectedProductLine={productLine}
            onSelect={setProductLine}
          />
        ) : null}
        <SecureNowHome secureNowHome />
      </>
    );
  }

  if (props.architectureHome !== undefined) {
    return (
      <>
        {showProductLineSwitch ? (
          <ProductLineHomeJobChooser
            selectedProductLine={productLine}
            onSelect={setProductLine}
          />
        ) : null}
        {props.architectureHome}
      </>
    );
  }

  return (
    <OperatorPageContainer variant="dashboard" className={OPERATOR_LAYOUT.sectionStack} data-testid="architecture-home-security-env-hint">
      <OperatorPageHeader
        title={ARCHITECTURE_HOME_SECURITY_ENV_HINT_TITLE}
        subtitle={ARCHITECTURE_HOME_SECURITY_ENV_HINT_BODY}
        navHref="/"
        headingLevel="h2"
      />
      <Link href={INTERNAL_PRODUCT_LINE_PATH} className={OPERATOR_LINK.inline}>
        {PRODUCT_LINE_OPEN_INTERNAL_LINK_LABEL}
      </Link>
    </OperatorPageContainer>
  );
}
