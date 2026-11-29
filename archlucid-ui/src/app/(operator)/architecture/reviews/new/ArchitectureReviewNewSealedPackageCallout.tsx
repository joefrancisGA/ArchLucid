import { ARCHITECTURE_REVIEW_NEW_SEALED_PACKAGE_LINE } from "@/lib/architecture/architecture-review-new-sealed-package-copy";
import { ARCHITECTURE_REVIEW_NEW_TENANT_VS_SAMPLE_LINE } from "@/lib/architecture/architecture-review-new-tenant-vs-sample-copy";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { REVIEWS_NEW_PROOF_COLLECTION_HINT } from "@/lib/reviews-new-path-copy";
import { cn } from "@/lib/utils";

/** Reviews /new — starting intake is not yet a sealed tenant package. */
export function ArchitectureReviewNewSealedPackageCallout(): React.JSX.Element {
  return (
    <p
      className={cn(
        "m-0 rounded-md border border-neutral-200 bg-neutral-50/80 px-3 py-2 dark:border-neutral-700 dark:bg-neutral-900/40",
        OPERATOR_TYPOGRAPHY.helper,
      )}
      role="status"
      data-testid="architecture-review-new-sealed-package-callout"
    >
      {ARCHITECTURE_REVIEW_NEW_SEALED_PACKAGE_LINE}{" "}
      <span data-testid="architecture-review-new-tenant-vs-sample-line">{ARCHITECTURE_REVIEW_NEW_TENANT_VS_SAMPLE_LINE}</span>{" "}
      {REVIEWS_NEW_PROOF_COLLECTION_HINT}
    </p>
  );
}
