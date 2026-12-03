"use client";

import { createContext, Fragment, useCallback, useContext, type ReactNode } from "react";

import { PinnedReviewContextPanel } from "@/components/reviews/PinnedReviewContextPanel";
import { ReviewPresenterSurface } from "@/components/reviews/ReviewPresenterSurface";
import { ReviewDetailPinnedContextLayout } from "@/components/reviews/ReviewDetailPinnedContextLayout";
import { ReviewDetailWorkspaceTabShell } from "@/components/reviews/ReviewDetailWorkspaceTabShell";
import {
  ReviewWorkbenchSelectionProvider,
} from "@/components/reviews/ReviewWorkbenchSelectionContext";
import { usePinnedReviewContext } from "@/hooks/use-pinned-review-context";
import { RunSummaryStreamProvider } from "@/components/runs/RunSummaryStreamProvider";
import { useOidcSessionKeepalive } from "@/hooks/use-oidc-session-keepalive";
import { useReviewDetailWorkspacePresenter } from "@/components/reviews/use-review-detail-workspace-presenter";
import { useReviewDetailWorkspaceSelection } from "@/components/reviews/use-review-detail-workspace-selection";
import { useReviewDetailWorkspaceTabs } from "@/components/reviews/use-review-detail-workspace-tabs";
import type { ReviewDetailTabActivityAt } from "@/lib/review-detail-tab-activity";
import {
  type ReviewDetailTabId,
  writeReviewDetailTabToUrl,
  reviewDetailFindingIdClearForTabNavigation,
  reviewDetailWorkbenchFocusForTabNavigation,
} from "@/lib/review-detail-workspace-tabs";
import { type ResolveReviewDetailVisibleTabsInput } from "@/lib/resolve-review-detail-visible-tabs";
import type { ReviewWorkspaceLifecycle } from "@/lib/resolve-review-workspace-lifecycle";
import { useWorkspaceMode } from "@/components/WorkspaceModeProvider";
import { REVIEW_PRESENTER_MODE_EMPTY_NOT_LOAD_FAILURE_LINE } from "@/lib/reviews/review-presenter-mode-empty-not-load-failure-copy";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { cn } from "@/lib/utils";

export type ReviewDetailTabCounts = {
  readonly findings?: number | null;
  readonly evidence?: number | null;
  readonly decisionsRemediation?: number | null;
};

export type ReviewDetailWorkspacePanels = {
  readonly overview: ReactNode;
  readonly findings: ReactNode;
  readonly evidence: ReactNode;
  readonly policies: ReactNode;
  readonly decisionsRemediation: ReactNode;
  readonly reviewPackage: ReactNode;
  readonly architecture: ReactNode;
  readonly activity: ReactNode;
};

export type ReviewDetailWorkspaceProps = {
  readonly runId: string;
  readonly lifecycle?: ReviewWorkspaceLifecycle;
  readonly tabActivityAt?: ReviewDetailTabActivityAt;
  readonly tabCounts?: ReviewDetailTabCounts;
  readonly panels: ReviewDetailWorkspacePanels;
  /** TB-2385: shown above non-activity tab panels while pipeline work remains. */
  readonly inPipelineBanner?: ReactNode | null;
  /** Shown once under the tab strip, above every panel (for example failure recovery). */
  readonly activePanelLead?: ReactNode | null;
  /** When omitted, all tabs stay primary (legacy / tests). */
  readonly tabLifecycle?: ResolveReviewDetailVisibleTabsInput;
  /** Tab-scoped "On this page" anchor nav rendered below the tab strip. */
  readonly tabSectionNav?: ReactNode | null;
  /** Asserted / inferred / skipped summary above workspace chrome. */
  readonly defensibilityStrip?: ReactNode | null;
  /** Primary finding title for presenter mode when a finding is selected. */
  readonly presenterFindingTitle?: string | null;
  readonly presenterFindingBody?: ReactNode | null;
  readonly presenterFindingActions?: ReactNode | null;
  /** IR-012: Working architecture-linked reviews redirect presenter to inhabited findings. */
  readonly suppressPresenterSurface?: boolean;
  /** When the URL omits reviewTab, open the first-review spine gate tab when present. */
  readonly visitDefaultReviewTabWhenUrlSilent?: ReviewDetailTabId | null;
  /** When the URL omits findingId, focus the first uncited finding for the open gate. */
  readonly visitDefaultFindingIdWhenUrlSilent?: string | null;
  /** When the URL omits hash, scroll to the first-review spine open-gate section when present. */
  readonly visitDefaultReviewHashWhenUrlSilent?: string | null;
  /** Working desk identity — upgrades flat peer URLs when syncing tabs (ADR 0077). */
  readonly parentArchitectureId?: string | null;
  /** When true, tab cognitive guidance steers to evidence before finalize. */
  readonly evidenceReferenceCountNotStored?: boolean;
};

type ReviewDetailWorkspaceTabContextValue = {
  readonly navigateTab: (tab: ReviewDetailTabId) => void;
};

const ReviewDetailWorkspaceTabContext = createContext<ReviewDetailWorkspaceTabContextValue | null>(null);

/** Tabbed review workspace with URL-backed `reviewTab` selection. */
export function ReviewDetailWorkspace(props: ReviewDetailWorkspaceProps): React.JSX.Element {
  const trackPipeline = props.tabLifecycle?.showProgressTracker === true && props.tabLifecycle.runCompleted !== true;

  return (
    <RunSummaryStreamProvider runId={props.runId} enabled={trackPipeline}>
      <ReviewDetailWorkspaceContents {...props} />
    </RunSummaryStreamProvider>
  );
}

function ReviewDetailWorkspaceContents(props: ReviewDetailWorkspaceProps): React.JSX.Element {
  const { isWorkingMode } = useWorkspaceMode();
  const tabs = useReviewDetailWorkspaceTabs(props);
  const presenter = useReviewDetailWorkspacePresenter();
  const pinContext = usePinnedReviewContext(props.runId);
  const selection = useReviewDetailWorkspaceSelection({
    activeTab: tabs.activeTab,
    initialFindingId: tabs.initialFindingId,
    workbenchFocusColumn: tabs.workbenchFocusColumn,
  });
  useOidcSessionKeepalive(isWorkingMode && !tabs.presenterMode);

  const presenterBody =
    props.presenterFindingBody ?? (
      <div className="space-y-8" data-testid="review-presenter-body">
        {props.defensibilityStrip ?? null}
        {props.panels.findings}
        {props.panels.activity}
      </div>
    );

  const workspaceBody = (
    <ReviewDetailWorkspaceTabContext.Provider value={{ navigateTab: tabs.navigateTab }}>
      <ReviewDetailPinnedContextLayout
        pinOpen={pinContext.isOpen}
        panel={
          pinContext.isOpen ? (
            <PinnedReviewContextPanel primaryRunId={props.runId} context={pinContext} />
          ) : null
        }
      >
        <ReviewDetailWorkspaceTabShell
          props={props}
          tabs={tabs}
          navigateTab={tabs.navigateTab}
          onEnterPresenter={presenter.enterPresenter}
        />
      </ReviewDetailPinnedContextLayout>
    </ReviewDetailWorkspaceTabContext.Provider>
  );

  const presenterTitle = (() => {
    if (props.presenterFindingTitle === undefined || props.presenterFindingTitle === null) {
      return "Finding title was not stored.";
    }

    const trimmed = props.presenterFindingTitle.trim();

    return trimmed.length > 0 ? trimmed : "Finding title was not stored.";
  })();

  const presenterFindingsEmpty = (props.tabCounts?.findings ?? 0) === 0;

  if (tabs.presenterMode && isWorkingMode && props.suppressPresenterSurface !== true) {
    return (
      <ReviewPresenterSurface
        title={props.presenterFindingTitle ?? "Review title was not stored."}
        body={
          <Fragment>
            {presenterFindingsEmpty ? (
              <p
                className={cn("m-0 mb-4 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
                data-testid="review-presenter-mode-empty-not-load-failure"
              >
                {REVIEW_PRESENTER_MODE_EMPTY_NOT_LOAD_FAILURE_LINE}
              </p>
            ) : null}
            {presenterBody}
          </Fragment>
        }
        actions={props.presenterFindingActions}
        onExit={presenter.exitPresenter}
      />
    );
  }

  return (
    <ReviewWorkbenchSelectionProvider
      initialFocusColumn={tabs.initialWorkbenchFocus}
      onFindingIdChange={selection.onFindingIdChange}
      onFocusColumnChange={selection.onFocusColumnChange}
    >
      {workspaceBody}
    </ReviewWorkbenchSelectionProvider>
  );
}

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
