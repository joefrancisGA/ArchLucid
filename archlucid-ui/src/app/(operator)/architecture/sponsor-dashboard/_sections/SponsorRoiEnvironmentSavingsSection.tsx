"use client";

import { cn } from "@/lib/utils";
import { useMemo } from "react";

import { OperatorApiProblem } from "@/components/operator/OperatorApiProblem";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { SecureNowSponsorRoiCollectionScopeHonestyLine } from "@/components/product-line/SecureNowSponsorRoiCollectionScopeHonestyLine";
import { useSponsorRoiEnvironmentSavingsQuery } from "@/hooks/use-sponsor-roi-environment-savings-query";
import { AMOUNT_NOT_RETURNED } from "@/lib/amount-display-copy";
import { formatUsd } from "@/lib/roi-assumptions";
import { toApiLoadFailure } from "@/lib/api-load-failure";
import { OPERATOR_KPI_CARD_DESCRIPTION, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import {
  BUYER_SPONSOR_DATA_SOURCE_NOTE,
  BUYER_SPONSOR_ENVIRONMENT_SAVINGS_DESCRIPTION,
} from "@/lib/buyer/buyer-polish-copy";

const SLICE_COLORS = ["#059669", "#2563eb", "#d97706", "#7c3aed", "#dc2626", "#64748b"];

function finiteEnvironmentSavingsUsd(value: unknown): number | null {
  if (typeof value !== "number" || !Number.isFinite(value)) {
    return null;
  }

  return value;
}

/** Display signed estimates alongside a composition bar only when shares are meaningful. */
export function SponsorRoiEnvironmentSavingsSection() {
  const savingsQuery = useSponsorRoiEnvironmentSavingsQuery();
  const slices = useMemo(() => (savingsQuery.data ?? []).map((slice, index) => ({
    environment: slice.environment,
    savings: finiteEnvironmentSavingsUsd(slice.estimatedUsdSavings),
    color: SLICE_COLORS[index % SLICE_COLORS.length],
  })), [savingsQuery.data]);
  const hasNegative = slices.some(({ savings }) => savings !== null && savings < 0);
  const hasUnreturned = slices.some(({ savings }) => savings === null);
  const positiveSlices = slices.filter((slice): slice is typeof slice & { savings: number } =>
    slice.savings !== null && slice.savings > 0,
  );
  const showShareBar = !hasNegative && positiveSlices.length > 0;
  const largestPositive = positiveSlices.reduce((largest, { savings }) => Math.max(largest, savings), 0);
  const loading = savingsQuery.isPending;
  const failure = savingsQuery.isError ? toApiLoadFailure(savingsQuery.error) : null;

  return (
    <Card>
      <CardHeader className="pb-2">
        <CardTitle className={OPERATOR_TYPOGRAPHY.cardTitle}>Savings by environment</CardTitle>
        <CardDescription className={OPERATOR_KPI_CARD_DESCRIPTION}>
          {`${BUYER_SPONSOR_ENVIRONMENT_SAVINGS_DESCRIPTION} ${BUYER_SPONSOR_DATA_SOURCE_NOTE}`}
        </CardDescription>
      </CardHeader>
      <CardContent>
        {loading ? (
          <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.body)}>Loading environment breakdown…</p>
        ) : null}
        {!loading && failure !== null ? (
          <div className="space-y-3" data-testid="exec-roi-environment-load-failed" role="alert">
            <OperatorApiProblem failure={failure} />
            <Button
              type="button"
              variant="outline"
              size="sm"
              onClick={() => {
                void savingsQuery.refetch();
              }}
              data-testid="exec-roi-environment-retry"
            >
              Retry load
            </Button>
          </div>
        ) : null}
        {!loading && failure === null && slices.length === 0 ? (
          <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.body)}>No tagged environment savings yet.</p>
        ) : null}
        {!loading && failure === null && slices.length > 0 ? (
          <div className="space-y-3" data-testid="exec-roi-environment-pie">
            <SecureNowSponsorRoiCollectionScopeHonestyLine testId="exec-roi-environment-collection-scope-honesty" />
            {showShareBar ? (
              <>
                {hasUnreturned ? (
                  <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
                    The bar shows shares of returned amounts only.
                  </p>
                ) : null}
                <div className="flex h-4 overflow-hidden rounded-full" aria-hidden="true" data-testid="exec-roi-environment-share-bar">
                  {positiveSlices.map(({ environment, savings, color }) => (
                    <div key={environment} style={{ flex: `${savings / largestPositive} 1 0%`, backgroundColor: color }} />
                  ))}
                </div>
              </>
            ) : null}
            {hasNegative ? (
              <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
                The share bar is not shown when an environment has negative savings.
              </p>
            ) : null}
            <ul className={cn("m-0 space-y-1 p-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.body)}>
              {slices.map(({ environment, savings, color }) => (
                <li key={environment} className="flex items-center justify-between gap-3">
                  <span className="inline-flex items-center gap-2">
                    {showShareBar && savings !== null && savings > 0 ? (
                      <span className="inline-block h-2.5 w-2.5 rounded-full" style={{ backgroundColor: color }} aria-hidden="true" />
                    ) : null}
                    {environment}
                  </span>
                  <span className="font-mono tabular-nums">{savings === null ? AMOUNT_NOT_RETURNED : formatUsd(savings)}</span>
                </li>
              ))}
            </ul>
          </div>
        ) : null}
      </CardContent>
    </Card>
  );
}
