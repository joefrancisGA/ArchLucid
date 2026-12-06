"use client";
import { cn } from "@/lib/utils";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";

import { useCallback, useEffect, useRef, useState } from "react";
import { usePathname, useRouter, useSearchParams } from "next/navigation";

import { ConfirmationDialog } from "@/components/ConfirmationDialog";
import { Button } from "@/components/ui/button";
import { toApiLoadFailure, type ApiLoadFailureState } from "@/lib/api-load-failure";
import {
  createOperatorSavedView,
  deleteOperatorSavedView,
  listOperatorSavedViews,
  type OperatorSavedView,
} from "@/lib/api/operator-saved-views";
import type { OperatorSavedViewPayload, OperatorSavedViewSurface } from "@/lib/operator/operator-saved-view-types";
import {
  operatorSavedViewHrefFromSearch,
  operatorSavedViewPanelsHrefFromSearch,
  parseOperatorSavedViewDeleteConfirmOpenFromSearch,
  parseOperatorSavedViewIdFromSearch,
} from "@/lib/operator/operator-saved-view-url";

type UseOperatorSavedViewsOptions = {
  surface: OperatorSavedViewSurface;
  enabled?: boolean;
};

/** Loads, creates, and deletes tenant/user-scoped operator saved views for one surface. */
export function useOperatorSavedViews(options: UseOperatorSavedViewsOptions) {
  const { surface, enabled = true } = options;
  const router = useRouter();
  const pathname = usePathname() ?? "/";
  const searchParams = useSearchParams();
  const viewIdParam = searchParams.get("viewId");
  const [views, setViews] = useState<OperatorSavedView[]>([]);
  const [loading, setLoading] = useState(false);
  const [saving, setSaving] = useState(false);
  const [deleting, setDeleting] = useState(false);
  const [failure, setFailure] = useState<ApiLoadFailureState | null>(null);
  const [selectedViewId, setSelectedViewIdState] = useState(
    () => parseOperatorSavedViewIdFromSearch(viewIdParam),
  );
  // Vitest tears down jsdom before late list/create/delete settles — skip setState then.
  const mountedRef = useRef(true);

  useEffect(() => {
    mountedRef.current = true;

    return () => {
      mountedRef.current = false;
    };
  }, []);

  const syncSelectedViewToUrl = useCallback(
    (viewId: string) => {
      router.replace(
        operatorSavedViewHrefFromSearch(searchParams.toString(), viewId.length > 0 ? viewId : null, pathname),
        { scroll: false },
      );
    },
    [pathname, router, searchParams],
  );

  const setSelectedViewId = useCallback(
    (viewId: string) => {
      setSelectedViewIdState(viewId);
      syncSelectedViewToUrl(viewId);
    },
    [syncSelectedViewToUrl],
  );

  useEffect(() => {
    setSelectedViewIdState(parseOperatorSavedViewIdFromSearch(viewIdParam));
  }, [viewIdParam]);

  const refresh = useCallback(async () => {
    if (!enabled) {
      return;
    }

    if (mountedRef.current) {
      setLoading(true);
      setFailure(null);
    }

    try {
      const nextViews = await listOperatorSavedViews(surface);

      if (!mountedRef.current) {
        return;
      }

      setViews(nextViews);
    } catch (error) {
      if (!mountedRef.current) {
        return;
      }

      setFailure(toApiLoadFailure(error));
    } finally {
      if (mountedRef.current) {
        setLoading(false);
      }
    }
  }, [enabled, surface]);

  useEffect(() => {
    void refresh();
  }, [refresh]);

  const saveView = useCallback(
    async (name: string, payload: OperatorSavedViewPayload, isShared: boolean) => {
      if (mountedRef.current) {
        setSaving(true);
        setFailure(null);
      }

      try {
        const created = await createOperatorSavedView({ surface, name, payload, isShared });

        if (!mountedRef.current) {
          return created;
        }

        setViews((current) => [...current, created].sort((left, right) => left.name.localeCompare(right.name)));
        setSelectedViewId(created.id);

        return created;
      } catch (error) {
        if (mountedRef.current) {
          setFailure(toApiLoadFailure(error));
        }

        throw error;
      } finally {
        if (mountedRef.current) {
          setSaving(false);
        }
      }
    },
    [setSelectedViewId, surface],
  );

  const deleteSelectedView = useCallback(async () => {
    if (selectedViewId.trim().length === 0) {
      return;
    }

    if (mountedRef.current) {
      setDeleting(true);
      setFailure(null);
    }

    try {
      await deleteOperatorSavedView(selectedViewId);

      if (!mountedRef.current) {
        return;
      }

      setViews((current) => current.filter((view) => view.id !== selectedViewId));
      setSelectedViewId("");
    } catch (error) {
      if (mountedRef.current) {
        setFailure(toApiLoadFailure(error));
      }

      throw error;
    } finally {
      if (mountedRef.current) {
        setDeleting(false);
      }
    }
  }, [selectedViewId, setSelectedViewId]);

  const selectedView = views.find((view) => view.id === selectedViewId) ?? null;

  return {
    views,
    loading,
    saving,
    deleting,
    failure,
    selectedViewId,
    setSelectedViewId,
    selectedView,
    refresh,
    saveView,
    deleteSelectedView,
  };
}

export type OperatorSavedViewsBarProps = {
  surface: OperatorSavedViewSurface;
  disabled?: boolean;
  className?: string;
  getCurrentPayload: () => OperatorSavedViewPayload;
  onLoadView: (view: OperatorSavedView) => void | Promise<void>;
};

/** Save, load, and delete controls for operator Audit and Graph saved views. */
export function OperatorSavedViewsBar(props: OperatorSavedViewsBarProps) {
  const { surface, disabled = false, className, getCurrentPayload, onLoadView } = props;
  const router = useRouter();
  const pathname = usePathname() ?? "/";
  const searchParams = useSearchParams();
  const {
    views,
    loading,
    saving,
    deleting,
    failure,
    selectedViewId,
    setSelectedViewId,
    selectedView,
    saveView,
    deleteSelectedView,
  } = useOperatorSavedViews({ surface, enabled: !disabled });
  const [saveName, setSaveName] = useState("");
  const [saveShared, setSaveShared] = useState(false);
  const [statusMessage, setStatusMessage] = useState<string | null>(null);
  const [pendingDeleteConfirm, setPendingDeleteConfirmState] = useState(false);

  const syncDeleteConfirmToUrl = useCallback(
    (confirmOpen: boolean) => {
      router.replace(
        operatorSavedViewPanelsHrefFromSearch(
          searchParams.toString(),
          { viewId: selectedViewId.length > 0 ? selectedViewId : null, deleteConfirmOpen: confirmOpen },
          pathname,
        ),
        { scroll: false },
      );
    },
    [pathname, router, searchParams, selectedViewId],
  );

  const setPendingDeleteConfirm = useCallback(
    (confirmOpen: boolean) => {
      setPendingDeleteConfirmState(confirmOpen);
      syncDeleteConfirmToUrl(confirmOpen);
    },
    [syncDeleteConfirmToUrl],
  );

  useEffect(() => {
    setPendingDeleteConfirmState(parseOperatorSavedViewDeleteConfirmOpenFromSearch(searchParams.get("savedViewDeleteConfirm")));
  }, [searchParams]);

  const myViews = views.filter((view) => view.isOwnedByCurrentUser !== false);
  const sharedViews = views.filter((view) => view.isShared === true && view.isOwnedByCurrentUser === false);

  const handleLoad = async () => {
    if (selectedView === null) {
      return;
    }

    setStatusMessage(null);
    await onLoadView(selectedView);
    setStatusMessage(`Loaded “${selectedView.name}”.`);
  };

  const trimmedSaveName = saveName.trim();
  const canSaveView = trimmedSaveName.length >= 2;

  const handleSave = async () => {
    if (!canSaveView) {
      return;
    }

    setStatusMessage(null);

    try {
      const created = await saveView(trimmedSaveName, getCurrentPayload(), saveShared);
      setSaveName("");
      setSaveShared(false);
      setStatusMessage(`Saved “${created.name}”.`);
    } catch {
      setStatusMessage("Could not save this view — check the name is unique.");
    }
  };

  const handleDelete = async () => {
    if (selectedView === null) {
      return;
    }

    const deletedName = selectedView.name;
    setStatusMessage(null);

    try {
      await deleteSelectedView();
      setStatusMessage(`Deleted “${deletedName}”.`);
    } catch {
      setStatusMessage("Could not delete the selected view.");
    }
  };

  return (
    <div
      className={cn(
        "mb-3 flex flex-col gap-2 rounded-md border border-neutral-200 bg-neutral-50 p-3 dark:border-neutral-700 dark:bg-neutral-900/60",
        className,
      )}
      data-testid={`operator-saved-views-${surface}`}
    >
      <div className="flex flex-wrap items-end gap-2">
        <label className={cn("min-w-[12rem] flex-1 font-medium text-neutral-700 dark:text-neutral-200", OPERATOR_TYPOGRAPHY.helper)}>
          Saved views
          <select
            value={selectedViewId}
            onChange={(event) => setSelectedViewId(event.target.value)}
            disabled={disabled || loading || views.length === 0}
            className={cn("mt-1 block w-full rounded-md border border-neutral-300 bg-white px-2 py-1.5 dark:border-neutral-600 dark:bg-neutral-950", OPERATOR_TYPOGRAPHY.body)}
            aria-label={`Load saved ${surface} view`}
          >
            <option value="">{loading ? "Loading…" : views.length === 0 ? "No saved views" : "Select a view"}</option>
            {myViews.length > 0 ? (
              <optgroup label="My views">
                {myViews.map((view) => (
                  <option key={view.id} value={view.id}>
                    {view.name}
                    {view.isShared ? " (shared)" : ""}
                  </option>
                ))}
              </optgroup>
            ) : null}
            {sharedViews.length > 0 ? (
              <optgroup label="Shared views">
                {sharedViews.map((view) => (
                  <option key={view.id} value={view.id}>
                    {view.name}
                  </option>
                ))}
              </optgroup>
            ) : null}
          </select>
        </label>
        <Button
          type="button"
          variant="outline"
          size="sm"
          disabled={disabled || loading || selectedView === null}
          onClick={() => void handleLoad()}
        >
          Load view
        </Button>
        <Button
          type="button"
          variant="outline"
          size="sm"
          disabled={disabled || loading || deleting || selectedView === null || selectedView.isOwnedByCurrentUser === false}
          onClick={() => {
            setPendingDeleteConfirm(true);
          }}
          data-testid={`operator-saved-views-delete-${surface}`}
        >
          {deleting ? "Deleting…" : "Delete"}
        </Button>
      </div>
      <div className="flex flex-wrap items-end gap-2">
        <label className={cn("min-w-[12rem] flex-1 font-medium text-neutral-700 dark:text-neutral-200", OPERATOR_TYPOGRAPHY.helper)}>
          Save current view as
          <input
            value={saveName}
            onChange={(event) => setSaveName(event.target.value)}
            disabled={disabled || saving}
            placeholder="My daily audit filters"
            className={cn("mt-1 block w-full rounded-md border border-neutral-300 bg-white px-2 py-1.5 dark:border-neutral-600 dark:bg-neutral-950", OPERATOR_TYPOGRAPHY.body)}
            aria-label={`Name for new ${surface} saved view`}
          />
        </label>
        <label className={cn("flex items-center gap-2 pb-2 text-neutral-700 dark:text-neutral-200", OPERATOR_TYPOGRAPHY.helper)}>
          <input
            type="checkbox"
            checked={saveShared}
            disabled={disabled || saving}
            onChange={(event) => setSaveShared(event.target.checked)}
          />
          Share with team
        </label>
        <Button type="button" variant="primary" size="sm" disabled={disabled || saving || !canSaveView} onClick={() => void handleSave()} data-testid={`operator-saved-views-save-${surface}`}>
          {saving ? "Saving…" : "Save view"}
        </Button>
      </div>
      {failure !== null ? (
        <p className={cn("m-0 text-red-700 dark:text-red-300", OPERATOR_TYPOGRAPHY.helper)} role="alert">
          {failure.message}
        </p>
      ) : null}
      {statusMessage !== null ? (
        <p className={cn("m-0 text-neutral-600 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.helper)} role="status">
          {statusMessage}
        </p>
      ) : null}

      <ConfirmationDialog
        open={pendingDeleteConfirm}
        onOpenChange={(open) => {
          if (!open) {
            setPendingDeleteConfirm(false);
          }
        }}
        title="Delete saved view?"
        description={
          selectedView !== null
            ? `Delete “${selectedView.name}”? This cannot be undone.`
            : "Delete the selected saved view? This cannot be undone."
        }
        confirmLabel="Delete view"
        variant="destructive"
        busy={deleting}
        onConfirm={() => {
          void handleDelete().finally(() => {
            setPendingDeleteConfirm(false);
          });
        }}
      />
    </div>
  );
}
