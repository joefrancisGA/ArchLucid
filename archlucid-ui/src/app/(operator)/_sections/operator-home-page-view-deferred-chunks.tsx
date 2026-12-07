"use client";

import type { JSX } from "react";

import { createDeferredComponentFromManifest } from "@/lib/operator/load-deferred-chunk-from-manifest";
import { cn } from "@/lib/utils";
import { OPERATOR_SURFACE_CARD_CLASS } from "@/lib/design-tokens";

const pilotCommandCenterLoadingWrapper = (loading: JSX.Element): JSX.Element => (
  <section aria-label="Home command center" data-testid="pilot-command-center-card-loading">
    {loading}
  </section>
);

/** TB-2145 / TB-2371 — pilot command center off home First Load JS (hydrates after first paint). */
export const PilotCommandCenterCardDeferred = createDeferredComponentFromManifest(
  "operator-home-command-center",
  {
    loadingClassName: cn(OPERATOR_SURFACE_CARD_CLASS, "h-48"),
    loadingTestId: "pilot-command-center-deferred-chunk-loading",
    loadingWrapper: pilotCommandCenterLoadingWrapper,
  },
);

export const OperatorHomeSponsorRoiStripDeferred = createDeferredComponentFromManifest(
  "operator-home-sponsor-roi",
  { suppressLoading: true },
);

export const OperatorHomeBelowFoldPanelsDeferred = createDeferredComponentFromManifest(
  "operator-home-below-fold",
  {
    loadingClassName: cn(OPERATOR_SURFACE_CARD_CLASS, "h-32"),
    loadingTestId: "operator-home-below-fold-deferred-skeleton",
  },
);

/** TB-2191 — stickiness cockpit off home First Load JS (both cards hydrate after first paint). */
export const OperatorHomeStickinessCockpitDeferred = createDeferredComponentFromManifest(
  "operator-home-stickiness",
  { suppressLoading: true },
);

/** Perf wave 12 — buyer-polished home hero off sync First Load JS. */
export const BuyerPolishedHomeHeroSectionDeferred = createDeferredComponentFromManifest("operator-home-hero", {
  loadingClassName: cn(OPERATOR_SURFACE_CARD_CLASS, "h-56"),
  loadingTestId: "buyer-polished-home-hero-deferred-chunk-loading",
});

/** Perf wave 12 — JWT home access gate off sync First Load JS. */
export const OperatorHomeGateDeferred = createDeferredComponentFromManifest("operator-home-gate", {
  loadingClassName: "min-h-[12rem]",
  loadingTestId: "operator-home-gate-deferred-chunk-loading",
});

/** Guided→Working graduation offer — conditional below primary cockpit. */
export const WorkspaceModeGuidedWorkingOfferHostDeferred = createDeferredComponentFromManifest(
  "operator-home-guided-working-offer",
  { suppressLoading: true },
);

/** Working-mode in-flight resume cluster — hydrate after primary cockpit. */
export const OperatorHomeInFlightSectionDeferred = createDeferredComponentFromManifest(
  "operator-home-in-flight-section",
  { suppressLoading: true },
);

/** Unfinished-work table rail — EnterpriseTable + draft registry off first paint. */
export const UnfinishedWorkRailDeferred = createDeferredComponentFromManifest(
  "operator-home-unfinished-work-rail",
  { suppressLoading: true },
);
