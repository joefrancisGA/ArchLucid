"use client";

import { createContext, useCallback, useContext, useMemo, type ReactNode } from "react";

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

type ReviewDetailWorkspaceRouteContextValue = {
  readonly runId: string;
  readonly architectureId: string | null;
};

const ReviewDetailWorkspaceRouteContext = createContext<ReviewDetailWorkspaceRouteContextValue | null>(null);

export type ReviewDetailWorkspaceRouteProviderProps = {
  readonly runId: string;
  readonly architectureId?: string | null;
  readonly children: ReactNode;
};

/** Supplies run/architecture ids for URL writers when tab navigation context is absent (deferred panel clients). */
export function ReviewDetailWorkspaceRouteProvider(
  props: ReviewDetailWorkspaceRouteProviderProps,
): React.JSX.Element {
  const architectureId = props.architectureId?.trim() ?? "";

  const value = useMemo(
    (): ReviewDetailWorkspaceRouteContextValue => ({
      runId: props.runId,
      architectureId: architectureId.length > 0 ? architectureId : null,
    }),
    [architectureId, props.runId],
  );

  return (
    <ReviewDetailWorkspaceRouteContext.Provider value={value}>
      {props.children}
    </ReviewDetailWorkspaceRouteContext.Provider>
  );
}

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
  const value = useMemo(
    (): ReviewDetailWorkspaceTabContextValue => ({ navigateTab: props.navigateTab }),
    [props.navigateTab],
  );

  return (
    <ReviewDetailWorkspaceTabContext.Provider value={value}>
      {props.children}
    </ReviewDetailWorkspaceTabContext.Provider>
  );
}

/** Navigates review tabs via workspace context when present; otherwise writes the URL directly. */
export function useReviewDetailTabNavigation(): (tab: ReviewDetailTabId) => void {
  const context = useContext(ReviewDetailWorkspaceTabContext);
  const routeContext = useContext(ReviewDetailWorkspaceRouteContext);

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
        runId: routeContext?.runId,
        architectureId: routeContext?.architectureId,
      });
    },
    [context, routeContext],
  );
}
