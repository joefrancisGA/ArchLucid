"use client";

import { BUYER_CTO_DEMO_LANDING_REDIRECT_STATUS } from "@/lib/buyer/buyer-polish-copy";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { cn } from "@/lib/utils";

/** Visible shell while packaged-demo home redirects to the sponsor landing step. */
export function CtoDemoSponsorLandingRedirectStatus(): React.JSX.Element {
  return (
    <p
      role="status"
      className={cn("m-0 p-4 text-neutral-600 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.body)}
      data-testid="cto-demo-landing-redirect-status"
    >
      {BUYER_CTO_DEMO_LANDING_REDIRECT_STATUS}
    </p>
  );
}