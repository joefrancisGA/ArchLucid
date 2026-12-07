"use client";

import type { ComponentType } from "react";

import { createDeferredComponentFromManifest } from "@/lib/operator/load-deferred-chunk-from-manifest";

import type { AlertsInboxDialogsProps } from "@/components/alerts/AlertsInboxDialogs";
import type { AlertsGovernanceContextPanelProps } from "@/components/alerts/AlertsGovernanceContextPanel";
import type { AlertsInboxInteractiveClientProps } from "@/components/alerts/AlertsInboxInteractiveClient";

/** Inbox controller + list — off route First Load JS (PP-02; mirrors findings queue deferral). */
export const AlertsInboxInteractiveClientDeferred: ComponentType<AlertsInboxInteractiveClientProps> =
  createDeferredComponentFromManifest("alerts-inbox-interactive-client", {
    loadingTestId: "alerts-inbox-interactive-deferred-chunk-loading",
  });

/** Triage + action-loop dialogs — off inbox First Load JS (wave 11). */
export const AlertsInboxDialogsDeferred: ComponentType<AlertsInboxDialogsProps> =
  createDeferredComponentFromManifest("alerts-inbox-dialogs", { suppressLoading: true });

export const AlertsGovernanceContextPanelDeferred: ComponentType<AlertsGovernanceContextPanelProps> =
  createDeferredComponentFromManifest("alerts-inbox-governance-context-panel", {
    loadingTestId: "alerts-inbox-deferred-chunk-loading",
  });

/** Buyer orientation strip — off alerts hub First Load JS when polished shell is on. */
export const AlertsHubBuyerChromeDeferred = createDeferredComponentFromManifest(
  "alerts-hub-buyer-chrome",
  { suppressLoading: true },
);