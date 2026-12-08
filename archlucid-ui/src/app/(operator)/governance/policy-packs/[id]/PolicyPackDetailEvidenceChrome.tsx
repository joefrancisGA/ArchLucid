"use client";

import { useProductionEvalChrome } from "@/hooks/useProductionDeskChrome";

import type { ReactNode } from "react";

import { LayerHeader } from "@/components/LayerHeader";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { HELP_PAGE_LAYOUT } from "@/lib/help/help-page-layout";
import {
  POLICY_PACK_DETAIL_BUYER_START_HERE_HELPER,
  POLICY_PACK_DETAIL_PAGE_LEAD,
  POLICY_PACK_DETAIL_PRIMARY_CONTENT_ID,
  POLICY_PACK_DETAIL_SKIP_LINK_LABEL,
  POLICY_PACK_DETAIL_START_HERE_CARD_TITLE,
} from "@/lib/policy/policy-pack-detail-page-copy";
import { cn } from "@/lib/utils";

import { PolicyPackDetailBuyerChrome } from "./PolicyPackDetailBuyerChrome";
import { PolicyPackDetailClaimOrientationStrip } from "./PolicyPackDetailClaimOrientationStrip";

type PolicyPackDetailEvidenceChromeProps = {
  readonly children: ReactNode;
};

/** Shared Evidence chrome for policy pack detail variants (GPI). */
export function PolicyPackDetailEvidenceChrome(
  props: PolicyPackDetailEvidenceChromeProps,
): React.JSX.Element {
  const buyerPolishedShell = useProductionEvalChrome();

  return (
    <div data-testid="policy-pack-detail-evidence-chrome">
      <a
        href={`#${POLICY_PACK_DETAIL_PRIMARY_CONTENT_ID}`}
        className={HELP_PAGE_LAYOUT.technicalReferenceSkipLink}
      >
        {POLICY_PACK_DETAIL_SKIP_LINK_LABEL}
      </a>

      {buyerPolishedShell ? (
        <LayerHeader pageKey="policy-packs" density="compact" className="mb-3 px-4" />
      ) : null}

      <main
        id={POLICY_PACK_DETAIL_PRIMARY_CONTENT_ID}
        tabIndex={-1}
        className="scroll-mt-24"
        data-testid="policy-pack-detail-primary-content"
      >
        {buyerPolishedShell ? (
          <div
            className="space-y-4 border-b border-neutral-200 px-4 pb-6 dark:border-neutral-800"
            data-testid="governance-policy-pack-detail-first-viewport"
          >
            <p
              className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.body)}
              data-testid="governance-policy-pack-detail-intro"
            >
              {POLICY_PACK_DETAIL_PAGE_LEAD}
            </p>
            <section
              className="space-y-2 rounded-md border border-neutral-200 bg-neutral-50/80 p-4 dark:border-neutral-700 dark:bg-neutral-900/40"
              data-testid="policy-pack-detail-start-here-panel"
              aria-labelledby="policy-pack-detail-start-here-heading"
            >
              <h2
                id="policy-pack-detail-start-here-heading"
                className={cn("m-0 text-al-text-primary", OPERATOR_TYPOGRAPHY.sectionTitle)}
              >
                {POLICY_PACK_DETAIL_START_HERE_CARD_TITLE}
              </h2>
              <p
                className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
                data-testid="governance-policy-pack-detail-buyer-start-here-helper"
              >
                {POLICY_PACK_DETAIL_BUYER_START_HERE_HELPER}
              </p>
            </section>
          </div>
        ) : null}
        {props.children}
        {buyerPolishedShell ? <PolicyPackDetailBuyerChrome /> : <PolicyPackDetailClaimOrientationStrip />}
      </main>
    </div>
  );
}
