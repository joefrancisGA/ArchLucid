"use client";

import type { ComponentType } from "react";

import { createDeferredComponentFromManifest } from "@/lib/operator/load-deferred-chunk-from-manifest";

import type { ArchLucidSealedReviewBuyerPathAutoProps } from "@/components/product-line/ArchLucidSealedReviewBuyerPathAuto";
import type { RunsIndexBeforeAfterPanelProps } from "@/components/runs/RunsIndexBeforeAfterPanel";
import type { RunsListClientProps } from "@/app/(operator)/architecture/reviews/RunsListClient";
import type { RunSummary } from "@/types/authority";
import type { ReviewsHubDisclosuresClientProps } from "./ReviewsHubDisclosuresClient";
import type { ReviewsWorkspaceSummary } from "./reviews-workspace-summary";

/** TB-2371 — welcome onboarding off reviews hub First Load JS. */
export const OperatorWelcomeOnboardingDeferred: ComponentType<{
  readonly serverEligible: boolean;
}> = createDeferredComponentFromManifest("reviews-hub-welcome-onboarding") as ComponentType<{
  readonly serverEligible: boolean;
}>;

export const ReviewsHubExploreSamplesDeferred: ComponentType = createDeferredComponentFromManifest(
  "reviews-hub-explore-samples",
);

export const ReviewsHubPackageIncludesDeferred: ComponentType = createDeferredComponentFromManifest(
  "reviews-hub-package-includes",
);

const ReviewsHubBeforeAfterDeltaPanelDeferredBase = createDeferredComponentFromManifest(
  "reviews-hub-before-after-delta",
  { suppressLoading: true },
);

export const ReviewsHubBeforeAfterDeltaPanelDeferred: ComponentType<{
  readonly embeddedInCollapsible?: boolean;
}> = ({ embeddedInCollapsible = false }) => (
  <ReviewsHubBeforeAfterDeltaPanelDeferredBase
    variant="top"
    embeddedInCollapsible={embeddedInCollapsible}
  />
);

export type ReviewsHubReviewInventoryDeferredProps = {
  readonly runs: readonly RunSummary[];
  readonly summary: ReviewsWorkspaceSummary;
  readonly totalCount: number;
  readonly pageSize: number;
  readonly hasMore?: boolean;
};

export const ReviewsHubReviewInventoryDeferred: ComponentType<ReviewsHubReviewInventoryDeferredProps> =
  createDeferredComponentFromManifest("reviews-hub-inventory") as ComponentType<ReviewsHubReviewInventoryDeferredProps>;

export const RunsIndexBeforeAfterPanelDeferred: ComponentType<RunsIndexBeforeAfterPanelProps> =
  createDeferredComponentFromManifest("reviews-hub-index-before-after") as ComponentType<RunsIndexBeforeAfterPanelProps>;

type RunsListAggregateErrorBoundaryProps = RunsListClientProps;

export const RunsListAggregateErrorBoundaryDeferred: ComponentType<RunsListAggregateErrorBoundaryProps> =
  createDeferredComponentFromManifest("reviews-hub-list-error-boundary") as ComponentType<RunsListAggregateErrorBoundaryProps>;

/** Below-fold analytics / more-ways disclosures — off reviews hub First Load JS. */
export const ReviewsHubDisclosuresClientDeferred: ComponentType<ReviewsHubDisclosuresClientProps> =
  createDeferredComponentFromManifest("reviews-hub-disclosures", {
    suppressLoading: true,
  }) as ComponentType<ReviewsHubDisclosuresClientProps>;

/** Draft resume rail — hidden for common single-draft hubs; hydrate after inventory. */
export const ReviewsHubResumeDraftsDeferred = createDeferredComponentFromManifest(
  "reviews-hub-resume-drafts",
  { suppressLoading: true },
);

/** Product-line sealed-review teaching strip — not required for inventory first paint. */
export const ArchLucidSealedReviewBuyerPathAutoDeferred: ComponentType<ArchLucidSealedReviewBuyerPathAutoProps> =
  createDeferredComponentFromManifest("reviews-hub-sealed-review-buyer-path", {
    suppressLoading: true,
  }) as ComponentType<ArchLucidSealedReviewBuyerPathAutoProps>;

/** Delta proof strip — often null until query ready; keep off hub First Load JS. */
export const RunsListProofHeadlineDeferred = createDeferredComponentFromManifest(
  "reviews-hub-proof-headline",
  { suppressLoading: true },
);

/** Continue-in-flight strip — enhancement after inventory, not title LCP. */
export const ReviewsHubContinueReviewStripDeferred = createDeferredComponentFromManifest(
  "reviews-hub-continue-review-strip",
  { suppressLoading: true },
);

/** Working-mode open-gate teaching strip — secondary to inventory. */
export const OperatorHomeWorkingOpenGateStripDeferred = createDeferredComponentFromManifest(
  "reviews-hub-working-open-gate-strip",
  { suppressLoading: true },
);
