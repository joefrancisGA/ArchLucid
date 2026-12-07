"use client";

import { ContextualPageHintStrip } from "@/components/ContextualPageHintStrip";
import { KeyboardShortcutsDiscoverabilityCoach } from "@/components/KeyboardShortcutsDiscoverabilityCoach";
import { DemoVsLiveChromeBanner } from "@/components/usability/DemoVsLiveChromeBanner";
import { ExplainThisViewBanner } from "@/components/usability/ExplainThisViewBanner";
import { FirstVisitHelpAutoOpen } from "@/components/usability/FirstVisitHelpAutoOpen";
import { PersistentWorkspaceNextActionStrip } from "@/components/usability/PersistentWorkspaceNextActionStrip";
import { PageContextualHelpFab } from "@/components/usability/PageContextualHelpFab";
import { CorePilotCompleteCelebrateStrip } from "@/components/usability/CorePilotCompleteCelebrateStrip";
import { GlobalSearchShortcutCoach } from "@/components/usability/GlobalSearchShortcutCoach";

export type AppShellMainAffordancesTeachingProps = {
  readonly teachingChromeVisible: boolean;
  readonly hideShortcutCoaches: boolean;
  readonly showPersistentWorkspaceNextActionStrip: boolean;
  readonly isOperatorHome: boolean;
  readonly staticDemoEnv: boolean;
};

/**
 * Teaching / help chrome for the operator main column.
 * Mounted after shell idle so coaches and FAB stay off First Load JS (TB-696 pattern).
 */
export function AppShellMainAffordancesTeaching(
  props: AppShellMainAffordancesTeachingProps,
): React.JSX.Element {
  if (!props.teachingChromeVisible) {
    return (
      <>
        {props.staticDemoEnv ? (
          <DemoVsLiveChromeBanner isStaticDemoEnv showWatermark className="mb-3" />
        ) : null}
        <PageContextualHelpFab />
      </>
    );
  }

  return (
    <>
      {props.showPersistentWorkspaceNextActionStrip ? <PersistentWorkspaceNextActionStrip /> : null}
      {props.isOperatorHome ? <CorePilotCompleteCelebrateStrip /> : null}
      {props.hideShortcutCoaches ? null : <GlobalSearchShortcutCoach />}
      <FirstVisitHelpAutoOpen />
      {props.hideShortcutCoaches ? null : <KeyboardShortcutsDiscoverabilityCoach />}
      {props.staticDemoEnv ? (
        <DemoVsLiveChromeBanner isStaticDemoEnv showWatermark className="mb-3" />
      ) : null}
      <ExplainThisViewBanner />
      <ContextualPageHintStrip />
      <PageContextualHelpFab />
    </>
  );
}
