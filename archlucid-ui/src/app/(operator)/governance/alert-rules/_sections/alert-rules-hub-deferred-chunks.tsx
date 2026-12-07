"use client";

import type { ComponentType } from "react";

import type { AlertRulesAlertsInboxVocabularyRailProps } from "@/components/AlertRulesAlertsInboxVocabularyRail";
import { createDeferredComponentFromManifest } from "@/lib/operator/load-deferred-chunk-from-manifest";

export const AlertRulesContentDeferred: ComponentType = createDeferredComponentFromManifest(
  "alert-rules-hub-conditions",
  { loadingTestId: "alert-rules-hub-tab-chunk-loading" },
);

export const AlertRoutingContentDeferred: ComponentType = createDeferredComponentFromManifest(
  "alert-rules-hub-routing",
  { loadingTestId: "alert-rules-hub-tab-chunk-loading" },
);

export const CompositeAlertRulesContentDeferred: ComponentType = createDeferredComponentFromManifest(
  "alert-rules-hub-composite-rules",
  { loadingTestId: "alert-rules-hub-tab-chunk-loading" },
);

export const AlertSimulationTuningSectionDeferred: ComponentType = createDeferredComponentFromManifest(
  "alert-rules-hub-simulation-tuning",
  { loadingTestId: "alert-rules-hub-tab-chunk-loading" },
);

/** Vocabulary rail — not required to paint the default rules tab. */
export const AlertRulesAlertsInboxVocabularyRailDeferred: ComponentType<AlertRulesAlertsInboxVocabularyRailProps> =
  createDeferredComponentFromManifest("alert-rules-hub-vocabulary-rail", {
    suppressLoading: true,
  }) as ComponentType<AlertRulesAlertsInboxVocabularyRailProps>;
