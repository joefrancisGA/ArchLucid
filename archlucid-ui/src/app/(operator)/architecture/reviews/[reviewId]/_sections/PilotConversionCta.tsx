"use client";

import { cn } from "@/lib/utils";
import Link from "next/link";

import { Button } from "@/components/ui/button";
import { SETTINGS_BILLING_PATH } from "@/lib/billing-and-plans-help-route";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";

type PilotConversionCtaProps = {
  readonly trialActive: boolean;
  readonly blocksAdditionalLlmExecution: boolean;
};

/**
 * Inline conversion CTA when trial LLM execution is blocked in buyer-polished run detail.
 */
export function PilotConversionCta(props: PilotConversionCtaProps) {
  const { trialActive, blocksAdditionalLlmExecution } = props;

  if (!trialActive || !blocksAdditionalLlmExecution) {
    return null;
  }

  return (
    <div
      role="region"
      aria-label="Pilot conversion call to action"
      className={cn(
        "rounded-md border border-rose-600/40 bg-al-surface-raised px-4 py-3 text-al-text-primary shadow-sm dark:border-rose-700/50",
        OPERATOR_TYPOGRAPHY.body,
      )}
      data-testid="pilot-conversion-cta"
    >
      <p className="m-0 font-semibold">Trial AI budget reached for this month</p>
      <p className="m-0 mt-1 leading-snug">
        Additional real-mode execution is blocked until billing is enabled for this workspace.
      </p>
      <div className="mt-3 flex flex-wrap gap-2">
        <Button asChild type="button" size="sm" variant="destructive">
          <Link href="/pricing#pricing-quote-request">Request quote</Link>
        </Button>
        <Button asChild type="button" size="sm" variant="outline">
          <Link href={`${SETTINGS_BILLING_PATH}#billing-plans`}>See paid plans</Link>
        </Button>
      </div>
    </div>
  );
}
