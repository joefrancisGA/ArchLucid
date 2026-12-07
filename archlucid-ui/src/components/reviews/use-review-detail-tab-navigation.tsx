"use client";

import { createContext, useCallback, useContext, type ReactNode } from "react";

import {
  type ReviewDetailTabId,
  writeReviewDetailTabToUrl,
  reviewDetailFindingIdClearForTabNavigation,
  reviewDetailWorkbenchFocusForTabNavigation,
} from "@/lib/review-detail-workspace-tabs";

type ReviewDetailWorkspaceTabContextValue = {
  readonly navigateTab: (tab: ReviewDetailTabId) => void;
};

const ReviewDetailWorkspaceTabContext = createContext<ReviewDetailWorkspaceTabContextValue | null>(null);

export type ReviewDetailWorkspaceTabProviderProps = {
  readonly navigateTab: (tab: ReviewDetailTabId) => void;
  readonly children: ReactNode;
};

/**
 * Leaf provider for review-tab navigation context.
 * Kept out of ReviewDetailWorkspace so banner/overview clients do not pull the full workspace graph (PP-01).
 */
export function ReviewDetailWorkspaceTabProvider(
  props: ReviewDetailWorkspaceTabProviderProps,
): React.JSX.Element {
  return (
    <ReviewDetailWorkspaceTabContext.Provider value={{ navigateTab: props.navigateTab }}>
      {props.children}
    </ReviewDetailWorkspaceTabContext.Provider>
  );
}

/** Navigates review tabs via workspace context when present; otherwise writes the URL directly. */
export function useReviewDetailTabNavigation(): (tab: ReviewDetailTabId) => void {
  const context = useContext(ReviewDetailWorkspaceTabContext);

  return useCallback(
    (tab: ReviewDetailTabId) => {
      if (context !== null) {
        context.navigateTab(tab);

        return;
      }

      writeReviewDetailTabToUrl(tab, {
        hash: null,
        findingId: reviewDetailFindingIdClearForTabNavigation(tab),
        workbenchFocus: reviewDetailWorkbenchFocusForTabNavigation(tab),
        presenter: null,
      });
    },
    [context],
  );
}
