"use client";

import { createContext, useContext } from "react";

export type RunDetailWorkspaceDisclosureContextValue = {
  /** When set, all `data-workspace-disclosure` sections use this open state. */
  readonly forcedExpanded: boolean | null;
  readonly expandAll: () => void;
  readonly collapseAll: () => void;
};

const RunDetailWorkspaceDisclosureContext = createContext<RunDetailWorkspaceDisclosureContextValue | null>(null);

export const RunDetailWorkspaceDisclosureContextProvider = RunDetailWorkspaceDisclosureContext.Provider;

export function useRunDetailWorkspaceDisclosureContext(): RunDetailWorkspaceDisclosureContextValue | null {
  return useContext(RunDetailWorkspaceDisclosureContext);
}

/** Expand/collapse-all + URL sync override for workspace disclosures; null when unset. */
export function useRunDetailWorkspaceDisclosureForcedOpen(): boolean | null {
  return useContext(RunDetailWorkspaceDisclosureContext)?.forcedExpanded ?? null;
}