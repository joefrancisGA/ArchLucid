"use client";

import Link from "next/link";
import { usePathname, useSearchParams } from "next/navigation";
import { useCallback, useEffect, useRef, useState } from "react";

import { OPERATOR_LINK, OPERATOR_SHELL_STICKY_TOP_CLASS, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { useResolvedReviewDetailActiveTab } from "@/hooks/use-resolved-review-detail-active-tab";
import { commitHrefIfChanged, readWindowLocationSearch } from "@/lib/navigation/replace-if-href-changed";
import {
  RUN_DETAIL_STICKY_ACTIONS_TECHNICAL_DETAIL_OPEN_PARAM,
  parseRunDetailStickyActionsTechnicalDetailOpenFromSearch,
  runDetailStickyActionsTechnicalDetailDisclosureHrefFromSearch,
} from "@/lib/reviews/run-detail-sticky-actions-technical-detail-disclosure-url";
import { cn } from "@/lib/utils";

import { contextualizeReviewPackagePrimaryActionForActiveTab } from "./contextualize-review-package-primary-action";
import { ReviewPackagePrimaryAction } from "./ReviewPackagePrimaryAction";
import {
  resolveReviewPackageApprovalBlockerKind,
  resolveReviewPackageBlockerHelperText} from "./resolve-review-package-approval-blocker";
import type { ResolveReviewPackagePrimaryActionInput } from "./resolve-review-package-primary-action";
import type { ReviewPackagePrimaryAction as ReviewPackagePrimaryActionModel } from "./resolve-review-package-primary-action";
import type { FinalizeReadinessBlock } from "@/types/finalize-readiness";

export type RunDetailWorkspaceStickyActionsProps = {
  readonly runId: string;
  readonly primaryAction: ReviewPackagePrimaryActionModel;
  readonly primaryActionContext: ResolveReviewPackagePrimaryActionInput;
  readonly commitBlockedReason: string | null;
  readonly commitBlockedBlocks?: readonly FinalizeReadinessBlock[];
  readonly commitBlockedTechnicalDetail?: string | null;
  readonly showProgressTracker: boolean;
  readonly manifestId: string | null | undefined;
  /** Working nested job parent for finalize success desk return (ADR 0098). */
  readonly parentArchitectureId?: string | null;
  /** When Do this next owns the page primary, demote the sticky duplicate to outline. */
  readonly pagePrimaryOwnedElsewhere?: boolean;
};

/**
 * Compact review actions below the page title, pinned under the shell header while the operator scrolls.
 *
 * The review workspace runs several viewports deep on the Evidence and Findings tabs, so an action bar
 * that scrolls away leaves the recommended next step unreachable from where the decision is formed.
 */
export function RunDetailWorkspaceStickyActions(
  props: RunDetailWorkspaceStickyActionsProps,
): React.JSX.Element | null {
  const pathname = usePathname() ?? "/";
  const searchParams = useSearchParams();
  const urlTechnicalDetailOpen = parseRunDetailStickyActionsTechnicalDetailOpenFromSearch(
    searchParams.get(RUN_DETAIL_STICKY_ACTIONS_TECHNICAL_DETAIL_OPEN_PARAM),
  );
  const [technicalDetailOpen, setTechnicalDetailOpenState] = useState(urlTechnicalDetailOpen);
  const technicalDetailOpenRef = useRef(technicalDetailOpen);
  technicalDetailOpenRef.current = technicalDetailOpen;

  const syncTechnicalDetailOpenToUrl = useCallback(
    (open: boolean) => {
      commitHrefIfChanged(
        runDetailStickyActionsTechnicalDetailDisclosureHrefFromSearch(readWindowLocationSearch(), open, pathname),
        { notify: false },
      );
    },
    [pathname],
  );

  const setTechnicalDetailOpen = useCallback(
    (open: boolean) => {
      if (technicalDetailOpenRef.current === open) {
        return;
      }

      technicalDetailOpenRef.current = open;
      setTechnicalDetailOpenState(open);
      syncTechnicalDetailOpenToUrl(open);
    },
    [syncTechnicalDetailOpenToUrl],
  );

  useEffect(() => {
    const syncTechnicalDetailOpenFromUrl = (): void => {
      const next = parseRunDetailStickyActionsTechnicalDetailOpenFromSearch(
        new URLSearchParams(window.location.search).get(RUN_DETAIL_STICKY_ACTIONS_TECHNICAL_DETAIL_OPEN_PARAM),
      );

      if (technicalDetailOpenRef.current === next) {
        return;
      }

      technicalDetailOpenRef.current = next;
      setTechnicalDetailOpenState(next);
    };

    syncTechnicalDetailOpenFromUrl();
    window.addEventListener("popstate", syncTechnicalDetailOpenFromUrl);

    return () => {
      window.removeEventListener("popstate", syncTechnicalDetailOpenFromUrl);
    };
  }, []);

  useEffect(() => {
    if (technicalDetailOpenRef.current === urlTechnicalDetailOpen) {
      return;
    }

    technicalDetailOpenRef.current = urlTechnicalDetailOpen;
    setTechnicalDetailOpenState(urlTechnicalDetailOpen);
  }, [urlTechnicalDetailOpen]);

  const activeTab = useResolvedReviewDetailActiveTab({
    tabLifecycle: {
      manifestId: props.manifestId,
      showProgressTracker: props.showProgressTracker,
      runCompleted: props.primaryActionContext.runCompleted}});
  const blockerKind = resolveReviewPackageApprovalBlockerKind({
    ...props.primaryActionContext,
    commitBlockedReason: props.commitBlockedReason});
  const contextualPrimaryAction = contextualizeReviewPackagePrimaryActionForActiveTab(
    props.primaryAction,
    activeTab,
    {
      ...props.primaryActionContext,
      commitBlockedReason: props.commitBlockedReason},
  );
  const blockingHelperText = resolveReviewPackageBlockerHelperText(blockerKind, {
    blockingFindingCount: props.primaryActionContext.blockingFindingCount,
    commitBlockedSummary: props.commitBlockedReason});
  const technicalDetail = props.commitBlockedTechnicalDetail?.trim() ?? "";
  const stickyCommitBlockedReason =
    contextualPrimaryAction.kind === "finalize-package"
      ? props.commitBlockedReason ?? (blockerKind !== "none" ? blockingHelperText : null)
      : props.commitBlockedReason;

  const hasLeftColumnContent =
    (blockerKind !== "none" && blockingHelperText !== null)
    || (props.manifestId && activeTab !== "decisions-remediation");

  if (props.pagePrimaryOwnedElsewhere === true && !hasLeftColumnContent) {
    return null;
  }

  return (
    <div
      className={cn(
        "sticky z-20 flex flex-wrap items-center justify-between gap-3 rounded-lg border border-neutral-200 bg-white/95 p-3 shadow-sm backdrop-blur supports-[backdrop-filter]:bg-white/80 dark:border-neutral-800 dark:bg-neutral-950/95 dark:supports-[backdrop-filter]:bg-neutral-950/80",
        OPERATOR_SHELL_STICKY_TOP_CLASS,
      )}
      data-testid="run-detail-sticky-actions"
    >
      <div className="min-w-0 flex-1 space-y-1">
        {blockerKind !== "none" && blockingHelperText !== null ? (
          <div className="space-y-1">
            <p className={cn("m-0 text-amber-900 dark:text-amber-100", OPERATOR_TYPOGRAPHY.helper)}>
              {blockingHelperText}
            </p>
            {technicalDetail.length > 0 ? (
              <details
                className={cn("text-neutral-700 dark:text-neutral-300", OPERATOR_TYPOGRAPHY.helper)}
                open={technicalDetailOpen}
                onToggle={(event) => {
                  if (event.target === event.currentTarget) {
                    setTechnicalDetailOpen(event.currentTarget.open);
                  }
                }}
              >
                <summary className="cursor-pointer font-medium">Technical detail</summary>
                <p className="m-0 mt-1">{technicalDetail}</p>
              </details>
            ) : null}
          </div>
        ) : props.manifestId && activeTab !== "decisions-remediation" ? (
          <p className={cn("m-0 text-neutral-600 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.helper)}>
            Ready to record an approval decision?{" "}
            <Link
              className={OPERATOR_LINK.nav}
              href={`/governance/approval-queue?runId=${encodeURIComponent(props.runId)}#governance-approval-requests`}
            >
              Open approval queue
            </Link>
          </p>
        ) : null}
      </div>
      <ReviewPackagePrimaryAction
        action={contextualPrimaryAction}
        runId={props.runId}
        hasGoldenManifest={Boolean(props.manifestId)}
        commitBlockedReason={stickyCommitBlockedReason}
        commitBlockedBlocks={props.commitBlockedBlocks}
        demoted={props.pagePrimaryOwnedElsewhere === true}
        parentArchitectureId={props.parentArchitectureId}
      />
    </div>
  );
}
