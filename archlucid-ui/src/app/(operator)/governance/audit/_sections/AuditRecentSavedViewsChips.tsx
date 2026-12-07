"use client";

import { useCallback, useEffect, useMemo, useState } from "react";

import { Button } from "@/components/ui/button";
import type { OperatorSavedView } from "@/lib/api/operator-saved-views";
import { useOperatorSavedViews } from "@/components/operator/OperatorSavedViewsBar";
import {
  clearAuditRecentSavedViews,
  readAuditRecentSavedViews,
  recordAuditRecentSavedView,
  replaceAuditRecentSavedViews,
  type AuditRecentSavedViewEntry,
} from "@/lib/audit-recent-saved-views";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { cn } from "@/lib/utils";

export type AuditRecentSavedViewsChipsProps = {
  readonly onLoadView: (view: OperatorSavedView) => void | Promise<void>;
};

/** Recent audit saved-view chips (max 3) for quick recall. */
export function AuditRecentSavedViewsChips(props: AuditRecentSavedViewsChipsProps): React.JSX.Element | null {
  const savedViewsState = useOperatorSavedViews({ surface: "audit" });
  const savedViews = savedViewsState.views;
  const savedViewsLoading = savedViewsState.loading;
  const [recentViews, setRecentViews] = useState<readonly AuditRecentSavedViewEntry[]>([]);

  useEffect(() => {
    setRecentViews(readAuditRecentSavedViews());
  }, []);

  const savedViewsById = useMemo(() => new Map(savedViews.map((view) => [view.id, view])), [savedViews]);

  const recallableRecentViews = useMemo(() => {
    if (savedViewsLoading) {
      return [] as const;
    }

    return recentViews.flatMap((entry) => {
      const view = savedViewsById.get(entry.viewId);

      if (view === undefined) {
        return [];
      }

      return [{ entry, view }];
    });
  }, [recentViews, savedViewsById, savedViewsLoading]);

  useEffect(() => {
    if (savedViewsLoading) {
      return;
    }

    const pruned = recentViews.filter((entry) => savedViewsById.has(entry.viewId));

    if (pruned.length === recentViews.length) {
      return;
    }

    replaceAuditRecentSavedViews(pruned);
    setRecentViews(pruned);
  }, [recentViews, savedViewsById, savedViewsLoading]);

  const loadRecentView = useCallback(
    (view: OperatorSavedView) => {
      recordAuditRecentSavedView({ viewId: view.id, name: view.name });
      setRecentViews(readAuditRecentSavedViews());
      void props.onLoadView(view);
    },
    [props.onLoadView],
  );

  if (recallableRecentViews.length === 0) {
    return null;
  }

  return (
    <div className="mb-3" data-testid="audit-recent-saved-views">
      <div className="mb-2 flex items-center justify-between gap-2">
        <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>Recent saved views</p>
        <Button
          type="button"
          variant="outline"
          size="sm"
          data-testid="audit-recent-saved-views-clear"
          onClick={() => {
            clearAuditRecentSavedViews();
            setRecentViews([]);
          }}
        >
          Clear
        </Button>
      </div>
      <div className="flex flex-wrap gap-2">
        {recallableRecentViews.map(({ entry, view }) => (
          <Button
            key={entry.viewId}
            type="button"
            variant="outline"
            size="sm"
            data-testid={`audit-recent-saved-view-${entry.viewId}`}
            disabled={savedViewsLoading}
            onClick={() => {
              loadRecentView(view);
            }}
          >
            {entry.name}
          </Button>
        ))}
      </div>
    </div>
  );
}

export function wrapAuditSavedViewLoad(
  onLoadView: (view: OperatorSavedView) => void | Promise<void>,
): (view: OperatorSavedView) => void | Promise<void> {
  return (view) => {
    recordAuditRecentSavedView({ viewId: view.id, name: view.name });
    return onLoadView(view);
  };
}