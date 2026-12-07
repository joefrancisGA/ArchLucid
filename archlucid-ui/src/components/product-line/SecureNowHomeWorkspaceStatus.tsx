"use client";

import Link from "next/link";

import { SecureNowHomeWorkspaceStatusCard } from "@/components/product-line/SecureNowHomeWorkspaceStatusCard";
import { SecureNowReturnHomeSection } from "@/components/product-line/SecureNowReturnHomeSection";
import { Button } from "@/components/ui/button";
import { useSecureNowHomeWorkspaceStatus } from "@/hooks/use-securenow-home-workspace-status";
import { CTA_WIDTH, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { SECURENOW_HOME_LOADING_NEXT_STEP } from "@/lib/product-line/securenow-home-workspace-status-copy";
import { cn } from "@/lib/utils";

/** First screen of SecureNow Home: what was seen, what can be trusted, and one next action. */
export function SecureNowHomeWorkspaceStatus(): React.JSX.Element {
  const status = useSecureNowHomeWorkspaceStatus();

  return (
    <section
      aria-labelledby="securenow-home-workspace-status-heading"
      className="space-y-4"
      data-testid="securenow-home-workspace-status"
      role={status.announceAlert ? "alert" : undefined}
    >
      <div className="space-y-2">
        {status.workspaceLabel !== null ? (
          <p className={cn("m-0", OPERATOR_TYPOGRAPHY.body)} data-testid="securenow-home-workspace-status-scope">
            {status.workspaceLabel}
          </p>
        ) : null}
        <h2
          id="securenow-home-workspace-status-heading"
          className={cn("m-0", OPERATOR_TYPOGRAPHY.cardTitle)}
          data-testid="securenow-home-workspace-status-headline"
        >
          {status.headline}
        </h2>
        {status.detail !== null ? (
          <p className={cn("m-0", OPERATOR_TYPOGRAPHY.body)} data-testid="securenow-home-workspace-status-detail">
            {status.detail}
          </p>
        ) : null}
        <div className="flex flex-wrap items-center gap-3">
          {status.primaryAction !== null ? (
            <Button className={CTA_WIDTH.content} variant="primary" size="sm" asChild>
              <Link href={status.primaryAction.href} data-testid="securenow-home-workspace-status-primary">
                {status.primaryAction.label}
              </Link>
            </Button>
          ) : (
            <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)} data-testid="securenow-home-workspace-status-primary-pending">
              {SECURENOW_HOME_LOADING_NEXT_STEP}
            </p>
          )}
          <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)} data-testid="securenow-home-workspace-status-read-only">
            {status.readOnlyClause}
          </p>
        </div>
      </div>
      <div className="grid gap-4 md:grid-cols-3">
        {status.cards.map((card) => (
          <SecureNowHomeWorkspaceStatusCard key={card.id} card={card} />
        ))}
      </div>
      {status.phase !== "loading" && status.phase !== "unavailable" ? (
        <SecureNowReturnHomeSection workspaceStatus={{ primaryHref: status.primaryAction?.href ?? null }} />
      ) : null}
    </section>
  );
}
