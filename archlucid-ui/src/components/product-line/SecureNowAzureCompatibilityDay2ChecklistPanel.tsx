import Link from "next/link";

import { DESIGN_TOKENS, OPERATOR_LINK, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import {
  SECURENOW_AZURE_COMPATIBILITY_DAY2_CHECKLIST_INTRO,
  SECURENOW_AZURE_COMPATIBILITY_DAY2_CHECKLIST_ITEMS,
  SECURENOW_AZURE_COMPATIBILITY_DAY2_PRIMARY_CTA_HREF,
  SECURENOW_AZURE_COMPATIBILITY_DAY2_PRIMARY_CTA_LABEL,
} from "@/lib/product-line/securenow-azure-compatibility-day2-checklist-copy";
import { cn } from "@/lib/utils";

/** SecureNow home — day-2 Azure compatibility checklist with reader-scope primary CTA. */
export function SecureNowAzureCompatibilityDay2ChecklistPanel(): React.JSX.Element {
  return (
    <section
      className={cn(DESIGN_TOKENS.callout.info, "space-y-3")}
      aria-labelledby="securenow-azure-compatibility-day2-checklist-heading"
      data-testid="securenow-azure-compatibility-day2-checklist"
    >
      <h2 id="securenow-azure-compatibility-day2-checklist-heading" className={cn("m-0", OPERATOR_TYPOGRAPHY.cardTitle)}>
        Azure compatibility (day 2)
      </h2>
      <p className={cn("m-0", OPERATOR_TYPOGRAPHY.body)}>{SECURENOW_AZURE_COMPATIBILITY_DAY2_CHECKLIST_INTRO}</p>
      <ul className={cn("m-0 list-disc space-y-1 pl-5", OPERATOR_TYPOGRAPHY.helper)}>
        {SECURENOW_AZURE_COMPATIBILITY_DAY2_CHECKLIST_ITEMS.map((item) => (
          <li key={item}>{item}</li>
        ))}
      </ul>
      <p className={cn("m-0", OPERATOR_TYPOGRAPHY.body)}>
        <Link
          className={OPERATOR_LINK.inline}
          href={SECURENOW_AZURE_COMPATIBILITY_DAY2_PRIMARY_CTA_HREF}
          data-testid="securenow-azure-compatibility-day2-primary-cta"
        >
          {SECURENOW_AZURE_COMPATIBILITY_DAY2_PRIMARY_CTA_LABEL}
        </Link>
      </p>
    </section>
  );
}