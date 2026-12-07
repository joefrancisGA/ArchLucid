"use client";

import { usePathname } from "next/navigation";

import { OperatorRecentViewsTracker } from "@/components/operator/OperatorRecentViewsTracker";
import { WorkingWorkspaceContinuityHydrator } from "@/components/operator/WorkingWorkspaceContinuityHydrator";
import { BuyerGoldenJourneyLayerContextStrip } from "@/components/shell/BuyerGoldenJourneyLayerContextStrip";
import { AppShellMainAffordancesTeachingDeferred } from "@/components/shell/app-shell-main-affordances-deferred-chunks";
import { WorkspaceModeGraduationOfferHost } from "@/components/workspace-mode/WorkspaceModeGraduationOfferHost";
import { GovernanceFindingsReturnStateTracker } from "@/components/usability/GovernanceFindingsReturnStateTracker";
import { ReviewsListReturnStateTracker } from "@/components/usability/ReviewsListReturnStateTracker";
import { useAppShellIdleOverlaysReady } from "@/hooks/use-app-shell-idle-overlays-ready";
import { isExplicitStaticDemoMarketingBuild } from "@/lib/buyer/buyer-demo-content-gating";
import { isPersistentWorkspaceNextActionStripPath } from "@/lib/persistent-workspace-next-action-strip-path";
import { useTeachingChromeVisible } from "@/lib/workspace-mode/use-teaching-chrome-visible";

/** Non-critical main-column affordances loaded after the shell paints. */
export function AppShellMainAffordances() {
  const pathname = usePathname() ?? "/";
  const teachingChromeVisible = useTeachingChromeVisible();
  const idleReady = useAppShellIdleOverlaysReady();
  const isOperatorHome = pathname === "/";
  const isPreferencesSettingsPath = pathname === "/account/preferences";
  const isHelpTopicPath = pathname === "/help" || pathname.startsWith("/help/");
  const isArchitectureScorecardPath = pathname === "/insights/architecture-scorecard";
  const isSettingsHubPath = pathname === "/administration";
  const isItsmOAuthCallbackPath = pathname === "/integrations/itsm/oauth/callback";
  const isDigestsHubPath = pathname === "/architecture/digests";
  const isReviewsHubPath = pathname === "/architecture/reviews";
  const isFirstReviewGuidePath = pathname === "/architecture/first-review-guide";
  const isAdvisoryScansHubPath =
    pathname === "/governance/advisory-scans" || pathname.startsWith("/governance/advisory-scans/");
  const isRecurrenceSchedulesPath =
    pathname === "/governance/recurrence-schedules" || pathname.startsWith("/governance/recurrence-schedules/");
  const hideShortcutCoaches =
    isPreferencesSettingsPath ||
    isHelpTopicPath ||
    isArchitectureScorecardPath ||
    isSettingsHubPath ||
    isItsmOAuthCallbackPath ||
    isDigestsHubPath ||
    isReviewsHubPath ||
    isFirstReviewGuidePath ||
    isAdvisoryScansHubPath ||
    isRecurrenceSchedulesPath;
  const showPersistentWorkspaceNextActionStrip = isPersistentWorkspaceNextActionStripPath(pathname);
  const staticDemoEnv = isExplicitStaticDemoMarketingBuild();

  return (
    <>
      <BuyerGoldenJourneyLayerContextStrip />
      <WorkingWorkspaceContinuityHydrator />
      <OperatorRecentViewsTracker />
      <ReviewsListReturnStateTracker />
      <GovernanceFindingsReturnStateTracker />
      {idleReady ? (
        <>
          <WorkspaceModeGraduationOfferHost />
          <AppShellMainAffordancesTeachingDeferred
            teachingChromeVisible={teachingChromeVisible}
            hideShortcutCoaches={hideShortcutCoaches}
            showPersistentWorkspaceNextActionStrip={showPersistentWorkspaceNextActionStrip}
            isOperatorHome={isOperatorHome}
            staticDemoEnv={staticDemoEnv}
          />
        </>
      ) : null}
    </>
  );
}
