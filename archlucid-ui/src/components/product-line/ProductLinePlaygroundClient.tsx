"use client";

import { useEffect, useState } from "react";

import { ProductLinePlaygroundBreadcrumb } from "@/app/(operator)/internal/product-line/_sections/ProductLinePlaygroundBreadcrumb";
import { ProductLinePlaygroundEvidenceOrientationStrip } from "@/components/evidence-orientation/registry/claim-and-sources-strips";
import { flattenNavLinks } from "@/lib/nav-config";
import { OPERATOR_LAYOUT, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { OperatorPageContainer } from "@/components/operator/OperatorPageContainer";
import { OperatorPageHeader } from "@/components/operator/OperatorPageHeader";
import { HELP_PAGE_LAYOUT } from "@/lib/help/help-page-layout";
import { INTERNAL_PRODUCT_LINE_PATH } from "@/lib/internal-ops-route-paths";
import { PRODUCT_LINE_PLAYGROUND_CLAIM_DISCIPLINE } from "@/lib/product-line/product-line-playground-evidence-copy";
import { cn } from "@/lib/utils";
import { Button } from "@/components/ui/button";
import { ProductLineSwitchBar } from "@/components/product-line/ProductLineSwitchBar";
import { useProductLine } from "@/components/product-line/ProductLineProvider";
import { PRODUCT_LINE_ASSIGNMENTS, type ProductLineAssignment } from "@/lib/product-line/product-line-assignment";
import {
  PRODUCT_LINE_PLAYGROUND_DUAL_START_NOTE,
  PRODUCT_LINE_PLAYGROUND_SUBTITLE,
  PRODUCT_LINE_PLAYGROUND_TITLE,
} from "@/lib/product-line/product-line-copy";
import { resolveProductLineAssignmentForPath } from "@/lib/product-line/product-line-path-access";
import {
  buildProductLinePlaygroundEnvSummary,
  formatProductLinePlaygroundActiveShellLabel,
  formatProductLinePlaygroundBuildEnvLabel,
  formatProductLinePlaygroundCookieLabel,
  formatProductLinePlaygroundOverrideCountLabel,
} from "@/lib/product-line/product-line-playground-summary";
import type { ProductLineId } from "@/lib/product-line/product-line-id";
import { readProductLineCookie } from "@/lib/product-line/product-line-storage";
import { resolveProductLineIdFromEnv } from "@/lib/product-line/resolve-product-line-id";

function catalogDefaultForHref(href: string): ProductLineAssignment {
  return resolveProductLineAssignmentForPath(href);
}

export function ProductLinePlaygroundClient(): React.JSX.Element {
  const {
    productLine,
    assignmentOverrides,
    setHrefAssignment,
    resetHrefAssignment,
    resetAllAssignments,
  } = useProductLine();
  const links = flattenNavLinks();
  const buildEnvProductLine = resolveProductLineIdFromEnv();
  const [cookieProductLine, setCookieProductLine] = useState<ProductLineId | null>(null);

  useEffect(() => {
    setCookieProductLine(readProductLineCookie());
  }, []);

  const envSummary = buildProductLinePlaygroundEnvSummary({
    buildEnvProductLine,
    cookieProductLine,
    activeProductLine: productLine,
    assignmentOverrides,
  });

  return (
    <OperatorPageContainer variant="dashboard" className={OPERATOR_LAYOUT.sectionStack} data-testid="product-line-playground">
      <a href="#product-line-playground-first-viewport" className={HELP_PAGE_LAYOUT.technicalReferenceSkipLink}>
        Skip to product line playground
      </a>

      <ProductLinePlaygroundBreadcrumb />

      <OperatorPageHeader
        navHref={INTERNAL_PRODUCT_LINE_PATH}
        title={PRODUCT_LINE_PLAYGROUND_TITLE}
        subtitle={PRODUCT_LINE_PLAYGROUND_SUBTITLE}
        headingLevel="h1"
        claimDiscipline={PRODUCT_LINE_PLAYGROUND_CLAIM_DISCIPLINE}
        claimDisciplineTestId="product-line-playground-header-claim-discipline"
      />

      <div
        id="product-line-playground-first-viewport"
        data-testid="product-line-playground-first-viewport"
        className={cn("scroll-mt-24 space-y-4", OPERATOR_LAYOUT.sectionStack)}
      >

      <section
        className="flex flex-col gap-1 rounded-md border border-neutral-200 bg-neutral-50 p-3 dark:border-neutral-700 dark:bg-neutral-900"
        data-testid="product-line-playground-env-summary"
        aria-label="Product line environment"
      >
        <p className={OPERATOR_TYPOGRAPHY.helper}>{formatProductLinePlaygroundBuildEnvLabel(envSummary.buildEnvProductLine)}</p>
        <p className={OPERATOR_TYPOGRAPHY.helper}>{formatProductLinePlaygroundCookieLabel(envSummary.cookieProductLine)}</p>
        <p className={OPERATOR_TYPOGRAPHY.helper}>{formatProductLinePlaygroundActiveShellLabel(envSummary.activeProductLine)}</p>
        <p className={OPERATOR_TYPOGRAPHY.helper}>
          {formatProductLinePlaygroundOverrideCountLabel(envSummary.assignmentOverrideCount)}
        </p>
        <p className={OPERATOR_TYPOGRAPHY.helper}>{PRODUCT_LINE_PLAYGROUND_DUAL_START_NOTE}</p>
      </section>

      <ProductLineSwitchBar />

      <Button type="button" size="sm" variant="outline" onClick={() => resetAllAssignments()}>
        Reset href assignments
      </Button>

      <p className={OPERATOR_TYPOGRAPHY.cardTitle}>Individual destinations</p>

      <table className="w-full border-collapse text-left" data-testid="product-line-assignment-table">
        <thead>
          <tr>
            <th className={OPERATOR_TYPOGRAPHY.helper} scope="col">
              Destination
            </th>
            <th className={OPERATOR_TYPOGRAPHY.helper} scope="col">
              Catalog default
            </th>
            <th className={OPERATOR_TYPOGRAPHY.helper} scope="col">
              Assignment
            </th>
          </tr>
        </thead>
        <tbody>
          {links.map((link) => {
            const catalogDefault = catalogDefaultForHref(link.href);
            const effective = resolveProductLineAssignmentForPath(link.href, assignmentOverrides);
            const override = assignmentOverrides[link.href];

            return (
              <tr key={link.href}>
                <td className={OPERATOR_TYPOGRAPHY.body}>
                  {link.label}
                  <span className={OPERATOR_TYPOGRAPHY.helper}> {link.href}</span>
                </td>
                <td className={OPERATOR_TYPOGRAPHY.helper}>{catalogDefault}</td>
                <td>
                  <select
                    aria-label={`Assignment for ${link.label}`}
                    className="rounded-md border border-neutral-300 bg-white px-2 py-1"
                    value={effective}
                    onChange={(event) => {
                      const next = event.target.value as ProductLineAssignment;

                      if (next === catalogDefault) {
                        resetHrefAssignment(link.href);

                        return;
                      }

                      setHrefAssignment(link.href, next);
                    }}
                  >
                    {PRODUCT_LINE_ASSIGNMENTS.map((assignment) => (
                      <option key={assignment} value={assignment}>
                        {assignment}
                        {override === assignment ? " (override)" : ""}
                      </option>
                    ))}
                  </select>
                </td>
              </tr>
            );
          })}
        </tbody>
      </table>

        <ProductLinePlaygroundEvidenceOrientationStrip />
      </div>
    </OperatorPageContainer>
  );
}
