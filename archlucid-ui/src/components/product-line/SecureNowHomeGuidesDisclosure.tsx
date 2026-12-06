import Link from "next/link";

import { OPERATOR_LINK, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { SECURENOW_HOME_GUIDES_DISCLOSURE_TITLE } from "@/lib/product-line/securenow-home-workspace-status-copy";
import {
  SECURENOW_RETURN_HOME_CANONICAL_GUIDE_HREF,
  SECURENOW_RETURN_HOME_CANONICAL_GUIDE_LABEL,
} from "@/lib/product-line/securenow-return-home-empty-copy";
import { cn } from "@/lib/utils";

import { SecureNowAcceleratorHomeSection } from "@/components/product-line/SecureNowAcceleratorHomeSection";
import { SecureNowBetaSkuContentsSection } from "@/components/product-line/SecureNowBetaSkuContentsSection";
import { SecureNowFirstHourHomeSection } from "@/components/product-line/SecureNowFirstHourHomeSection";
import { SecureNowPilotSpineHomeSection } from "@/components/product-line/SecureNowPilotSpineHomeSection";
import { SecureNowReadoutPackHomeSection } from "@/components/product-line/SecureNowReadoutPackHomeSection";
import { SecureNowReviewerHomeSection } from "@/components/product-line/SecureNowReviewerHomeSection";
import { SecureNowScenarioHomeSection } from "@/components/product-line/SecureNowScenarioHomeSection";
import { SecureNowSelfServiceHomeSection } from "@/components/product-line/SecureNowSelfServiceHomeSection";
import { SecureNowSponsorHomeSection } from "@/components/product-line/SecureNowSponsorHomeSection";

/**
 * Accelerator, pilot, reviewer, and sponsor material stays reachable, but it is closed
 * so it does not compete with the workspace status block.
 */
export function SecureNowHomeGuidesDisclosure(): React.JSX.Element {
  return (
    <details
      className="rounded-md border border-neutral-200 bg-white p-4 dark:border-neutral-800 dark:bg-neutral-950"
      data-testid="securenow-home-guides-disclosure"
    >
      <summary className={cn("cursor-pointer font-medium text-al-text-primary", OPERATOR_TYPOGRAPHY.cardTitle)}>
        {SECURENOW_HOME_GUIDES_DISCLOSURE_TITLE}
      </summary>
      <div className="mt-4 space-y-4">
        <SecureNowBetaSkuContentsSection showQuoteLink={false} />
        <SecureNowAcceleratorHomeSection />
        <SecureNowPilotSpineHomeSection />
        <SecureNowReadoutPackHomeSection />
        <SecureNowFirstHourHomeSection />
        <SecureNowSelfServiceHomeSection />
        <SecureNowScenarioHomeSection />
        <SecureNowReviewerHomeSection />
        <SecureNowSponsorHomeSection />
        <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)} data-testid="securenow-home-return-guide">
          <Link className={OPERATOR_LINK.inline} href={SECURENOW_RETURN_HOME_CANONICAL_GUIDE_HREF}>
            {SECURENOW_RETURN_HOME_CANONICAL_GUIDE_LABEL}
          </Link>
        </p>
      </div>
    </details>
  );
}
