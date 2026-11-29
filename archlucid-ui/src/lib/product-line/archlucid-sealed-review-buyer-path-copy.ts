import { FIRST_ARCHITECTURE_REVIEW_HELP_PATH } from "@/lib/first-architecture-review-help-route";

export const ARCHLUCID_SEALED_REVIEW_BUYER_PATH_LEAD =
  "A sealed review record is the buyer-facing authority — drafts, compare deltas, and exports stay subordinate until finalize commits the manifest." as const;

export const ARCHITECTURE_REVIEWS_NEW_HREF = "/architecture/reviews/new" as const;
export const ARCHLUCID_SEALED_REVIEW_NEW_REVIEW_INTAKE_LABEL = "Start tenant review" as const;
export const ARCHLUCID_SEALED_REVIEW_NEW_REVIEW_INTAKE_LINE =
  "Time-to-value on a tenant review starts on intake — attach evidence before expecting a sealed record." as const;

export const ARCHLUCID_SEALED_REVIEW_BUYER_PATH_NOT_SOURCES_LINE =
  "The reviews hub orients working operators; it is not a sealed-review diligence Sources package." as const;

export const ARCHLUCID_SEALED_REVIEW_COMPARE_HREF = "/insights/compare-two-reviews" as const;
export const ARCHLUCID_SEALED_REVIEW_COMPARE_LABEL = "Compare two reviews" as const;

export const ARCHLUCID_SEALED_REVIEW_SEALED_RECORDS_HREF = "/governance/sealed-records" as const;
export const ARCHLUCID_SEALED_REVIEW_SEALED_RECORDS_LABEL = "Sealed records" as const;

export const ARCHLUCID_SEALED_REVIEW_FINALIZE_HELP_HREF = `${FIRST_ARCHITECTURE_REVIEW_HELP_PATH}#run-the-first-review` as const;
export const ARCHLUCID_SEALED_REVIEW_FINALIZE_HELP_LABEL = "Finalize discipline" as const;
