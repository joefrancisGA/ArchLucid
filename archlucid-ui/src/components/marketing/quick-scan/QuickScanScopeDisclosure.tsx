"use client";

import type { ReactNode } from "react";

import { QUICK_SCAN_SCOPE_DISCLOSURE_BODY } from "@/lib/quick-scan-evidence-copy";
import {
  QUICK_SCAN_SCOPE_DISCLOSURE_OPEN_PARAM,
  parseQuickScanScopeDisclosureOpenFromSearch,
  quickScanScopeDisclosureHrefFromSearch,
} from "@/lib/quick-scan/quick-scan-scope-disclosure-url";
import { TRUST_CENTER_PUBLIC_LAYOUT } from "@/lib/trust-center-public-layout";
import { usePublicBookmarkDisclosure } from "@/hooks/use-public-bookmark-disclosure";
import { cn } from "@/lib/utils";

/** Demoted scope boundary — what this marketing page does not replace. */
export function QuickScanScopeDisclosure(): ReactNode {
  const { open, onSummaryClick } = usePublicBookmarkDisclosure({
    fallbackPathname: "/quick-scan",
    paramName: QUICK_SCAN_SCOPE_DISCLOSURE_OPEN_PARAM,
    parseOpen: parseQuickScanScopeDisclosureOpenFromSearch,
    disclosureHref: quickScanScopeDisclosureHrefFromSearch,
  });

  return (
    <details
      className={TRUST_CENTER_PUBLIC_LAYOUT.vocabularyDisclosure}
      data-testid="quick-scan-scope-disclosure"
      open={open}
    >
      <summary className={TRUST_CENTER_PUBLIC_LAYOUT.vocabularySummary} onClick={onSummaryClick}>
        What this page is not
      </summary>
      <div className={TRUST_CENTER_PUBLIC_LAYOUT.vocabularyBody}>
        <p className={cn("m-0 text-al-text-secondary", TRUST_CENTER_PUBLIC_LAYOUT.vocabularyIntro)}>
          {QUICK_SCAN_SCOPE_DISCLOSURE_BODY}
        </p>
      </div>
    </details>
  );
}
