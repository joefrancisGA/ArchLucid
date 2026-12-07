"use client";

import { useAppShellIdleOverlaysReady } from "@/hooks/use-app-shell-idle-overlays-ready";
import { useReviewPresenterChromeActive } from "@/hooks/use-review-presenter-chrome-active";

import { Suspense } from "react";

import {
  BuyerCtoDemoTourOverlayDeferred,
  CorePilotWizardLauncherDeferred,
  CtoDemoOfflineAutoFallbackListenerDeferred,
  CtoDemoPanicModeBannerDeferred,
  CtoDemoSpotlightOverlayDeferred,
  OnboardingTourDeferred,
  PilotBaselineWizardLauncherDeferred,
  RegistrationOnboardingTourAutoStartDeferred,
} from "./app-shell-idle-overlays-deferred-chunks";

/** Wizard, demo, and onboarding overlays after first paint / idle (TB-696). */
export function AppShellIdleOverlays() {
  const ready = useAppShellIdleOverlaysReady();
  const presenterQuiet = useReviewPresenterChromeActive();

  if (!ready || presenterQuiet) {
    return null;
  }

  return (
    <>
      <OnboardingTourDeferred />
      <Suspense fallback={null}>
        <RegistrationOnboardingTourAutoStartDeferred />
      </Suspense>
      <CorePilotWizardLauncherDeferred />
      <PilotBaselineWizardLauncherDeferred />
      <CtoDemoOfflineAutoFallbackListenerDeferred />
      <CtoDemoPanicModeBannerDeferred />
      <CtoDemoSpotlightOverlayDeferred />
      <BuyerCtoDemoTourOverlayDeferred />
    </>
  );
}
