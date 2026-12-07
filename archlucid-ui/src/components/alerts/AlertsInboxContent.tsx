"use client";

import type { AlertsInboxInteractiveClientProps } from "@/components/alerts/AlertsInboxInteractiveClient";
import { AlertsInboxInteractiveClientDeferred } from "@/components/alerts/alerts-inbox-deferred-chunks";

export type AlertsInboxContentProps = AlertsInboxInteractiveClientProps;

/** Thin client entry for the alerts inbox (TB-564); interactive body is deferred (PP-02). */
export function AlertsInboxContent(props: AlertsInboxContentProps = {}) {
  return <AlertsInboxInteractiveClientDeferred initialModel={props.initialModel ?? null} />;
}
