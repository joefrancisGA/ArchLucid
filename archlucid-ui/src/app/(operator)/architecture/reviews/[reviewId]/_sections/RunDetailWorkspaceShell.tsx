"use client";

import { useCallback, useEffect, useMemo, useState } from "react";
import { usePathname, useSearchParams } from "next/navigation";

import { Button } from "@/components/ui/button";
import { cn } from "@/lib/utils";
import { OPERATOR_LAYOUT } from "@/lib/design-tokens";
import {
  RUN_DETAIL_WORKSPACE_DISCLOSURES_EXPANDED_PARAM,
  parseRunDetailWorkspaceDisclosuresExpandedFromSearch,
  runDetailWorkspaceDisclosuresExpandedHrefFromSearch,
} from "@/lib/runs/run-detail-workspace-disclosures-expanded-disclosure-url";
import {
  RunDetailWorkspaceDisclosureContextProvider,
  useRunDetailWorkspaceDisclosureContext,
  type RunDetailWorkspaceDisclosureContextValue,
} from "@/lib/runs/run-detail-workspace-disclosure-context";
import { commitHrefIfChanged } from "@/lib/navigation/replace-if-href-changed";

export type RunDetailWorkspaceLayoutProps = {
  readonly main: React.ReactNode;
  readonly rail: React.ReactNode | null;
  readonly stickyActions?: React.ReactNode;
};

/** Lightweight workspace grid — kept sync so deferred chrome chunks stay out of the entry graph. */
export function RunDetailWorkspaceLayout(props: RunDetailWorkspaceLayoutProps): React.JSX.Element {
  return (
    <div className={cn("space-y-4", OPERATOR_LAYOUT.sectionStack)} data-testid="run-detail-workspace-layout">
      {props.stickyActions !== null && props.stickyActions !== undefined ? (
        <div className="hidden lg:block">{props.stickyActions}</div>
      ) : null}
      <div
        className={cn(
          "grid gap-6",
          props.rail !== null ? "lg:grid-cols-[minmax(0,1fr)_280px]" : "lg:grid-cols-1",
        )}
        data-operator-side-rail-kind={props.rail !== null ? "working-object" : "none"}
      >
        <div className={cn("min-w-0 space-y-4", OPERATOR_LAYOUT.sectionStack)}>{props.main}</div>
        {props.rail !== null ? (
          <aside className="space-y-4" data-testid="run-detail-working-object-rail">
            <div className="space-y-4 lg:sticky lg:top-36">{props.rail}</div>
          </aside>
        ) : null}
      </div>
    </div>
  );
}

function applyNativeWorkspaceDisclosuresExpanded(expanded: boolean): void {
  const nodes = document.querySelectorAll<HTMLDetailsElement>("details[data-workspace-disclosure]");

  for (const node of nodes) {
    if (node.open !== expanded) {
      node.open = expanded;
    }
  }
}

/** Client wrapper that toggles all `[data-workspace-disclosure]` details elements. */
export function RunDetailWorkspaceDisclosureProvider(props: {
  readonly children: React.ReactNode;
}): React.JSX.Element {
  const pathname = usePathname() ?? "/";
  const searchParams = useSearchParams();
  const urlDisclosuresExpanded = parseRunDetailWorkspaceDisclosuresExpandedFromSearch(
    searchParams.get(RUN_DETAIL_WORKSPACE_DISCLOSURES_EXPANDED_PARAM),
  );
  const [forcedExpanded, setForcedExpanded] = useState<boolean | null>(urlDisclosuresExpanded);
  const [revision, setRevision] = useState(0);

  const syncDisclosuresExpandedToUrl = useCallback(
    (expanded: boolean) => {
      commitHrefIfChanged(
        runDetailWorkspaceDisclosuresExpandedHrefFromSearch(window.location.search.slice(1), expanded, pathname),
        { notify: false },
      );
    },
    [pathname],
  );

  const applyForcedExpanded = useCallback((expanded: boolean | null): void => {
    setForcedExpanded(expanded);

    if (expanded !== null) {
      applyNativeWorkspaceDisclosuresExpanded(expanded);
      setRevision((value) => value + 1);
    }
  }, []);

  const expandAll = useCallback(() => {
    applyForcedExpanded(true);
    syncDisclosuresExpandedToUrl(true);
  }, [applyForcedExpanded, syncDisclosuresExpandedToUrl]);

  const collapseAll = useCallback(() => {
    applyForcedExpanded(false);
    syncDisclosuresExpandedToUrl(false);
  }, [applyForcedExpanded, syncDisclosuresExpandedToUrl]);

  useEffect(() => {
    const syncDisclosuresExpandedFromUrl = (): void => {
      applyForcedExpanded(
        parseRunDetailWorkspaceDisclosuresExpandedFromSearch(
          new URLSearchParams(window.location.search).get(RUN_DETAIL_WORKSPACE_DISCLOSURES_EXPANDED_PARAM),
        ),
      );
    };

    syncDisclosuresExpandedFromUrl();
    window.addEventListener("popstate", syncDisclosuresExpandedFromUrl);

    return () => {
      window.removeEventListener("popstate", syncDisclosuresExpandedFromUrl);
    };
  }, [applyForcedExpanded]);

  useEffect(() => {
    applyForcedExpanded(urlDisclosuresExpanded);
  }, [applyForcedExpanded, urlDisclosuresExpanded]);

  useEffect(() => {
    if (forcedExpanded === null) {
      return;
    }

    applyNativeWorkspaceDisclosuresExpanded(forcedExpanded);
  }, [forcedExpanded, revision, props.children]);

  const contextValue = useMemo(
    (): RunDetailWorkspaceDisclosureContextValue => ({
      forcedExpanded,
      expandAll,
      collapseAll,
    }),
    [collapseAll, expandAll, forcedExpanded],
  );

  return (
    <RunDetailWorkspaceDisclosureContextProvider value={contextValue}>
      <div data-workspace-disclosure-revision={revision}>{props.children}</div>
    </RunDetailWorkspaceDisclosureContextProvider>
  );
}

/** Expand/collapse affordance for workspace `<details>` heroes — place adjacent to tabbed sections. */
export function RunDetailWorkspaceDisclosureControls(): React.JSX.Element | null {
  const context = useRunDetailWorkspaceDisclosureContext();

  if (context === null) {
    return null;
  }

  return (
    <div
      className="flex flex-wrap items-center justify-end gap-2"
      data-testid="run-detail-disclosure-controls"
    >
      <Button type="button" variant="outline" size="sm" onClick={context.expandAll}>
        Expand all
      </Button>
      <Button type="button" variant="outline" size="sm" onClick={context.collapseAll}>
        Collapse all
      </Button>
    </div>
  );
}