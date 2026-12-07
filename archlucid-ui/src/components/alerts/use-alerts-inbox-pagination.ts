"use client";

import { useRouter, useSearchParams } from "next/navigation";
import { useCallback, useEffect, useState } from "react";

import type { AlertsInboxPageModel } from "@/app/(operator)/governance/alerts/_sections/alerts-inbox-page-model";
import {
  alertsInboxStatusHrefFromSearch,
  parseAlertsInboxStatusFromSearch,
} from "@/lib/governance/alerts-inbox-status-url";
import {
  alertsInboxCursorHrefFromSearch,
  parseAlertsInboxCursorFromSearch,
} from "@/lib/governance/alerts-inbox-cursor-url";
import { parseAlertsInboxSeverityFromSearch } from "@/lib/governance/alerts-inbox-severity-url";

type PaginationState = {
  status: string;
  severity: string;
  // The empty cursor is always the first page.
  cursorStack: string[];
};

function stackForCursor(cursor: string): string[] {
  return cursor === "" ? [""] : ["", cursor];
}

export function useAlertsInboxPagination(initialModel: AlertsInboxPageModel | null) {
  const router = useRouter();
  const searchParams = useSearchParams();
  const urlStatus = parseAlertsInboxStatusFromSearch(searchParams.get("status"));
  const urlSeverity = parseAlertsInboxSeverityFromSearch(searchParams.get("severity"));
  const urlCursor = parseAlertsInboxCursorFromSearch(searchParams.get("cursor"));
  const [{ status, cursorStack }, setPagination] = useState<PaginationState>(() => ({
    status: initialModel?.status ?? urlStatus,
    severity: urlSeverity,
    cursorStack: stackForCursor(urlCursor || initialModel?.cursor || ""),
  }));

  useEffect(() => {
    // Router acknowledgments must not replay the old URL on a local state update.
    setPagination((current) => {
      if (current.status !== urlStatus || current.severity !== urlSeverity) {
        return { status: urlStatus, severity: urlSeverity, cursorStack: stackForCursor(urlCursor) };
      }

      if (current.cursorStack.at(-1) === urlCursor) {
        return current;
      }

      const index = current.cursorStack.lastIndexOf(urlCursor);
      return {
        ...current,
        cursorStack: index < 0 ? stackForCursor(urlCursor) : current.cursorStack.slice(0, index + 1),
      };
    });
  }, [urlCursor, urlSeverity, urlStatus]);

  const syncCursorToUrl = useCallback(
    (nextCursor: string) => {
      router.replace(alertsInboxCursorHrefFromSearch(searchParams.toString(), nextCursor), { scroll: false });
    },
    [router, searchParams],
  );

  const cursor = cursorStack[cursorStack.length - 1] ?? "";
  const page = cursorStack.length;
  const canGoPrevious = cursorStack.length > 1;

  const changeStatusFilter = useCallback(
    (value: string): void => {
      setPagination((current) => ({ ...current, status: value, cursorStack: [""] }));
      router.replace(alertsInboxStatusHrefFromSearch(searchParams.toString(), value), { scroll: false });
    },
    [router, searchParams],
  );

  function goNextPage(nextCursor: string): void {
    if (nextCursor === "" || nextCursor === cursor) {
      return;
    }

    setPagination((current) =>
      current.cursorStack.at(-1) === nextCursor
        ? current
        : { ...current, cursorStack: [...current.cursorStack, nextCursor] },
    );
    syncCursorToUrl(nextCursor);
  }

  function goPreviousPage(): void {
    if (!canGoPrevious) {
      return;
    }

    const nextStack = cursorStack.slice(0, -1);
    setPagination((current) => ({ ...current, cursorStack: nextStack }));
    syncCursorToUrl(nextStack.at(-1) ?? "");
  }

  return {
    status,
    cursor,
    page,
    canGoPrevious,
    changeStatusFilter,
    goNextPage,
    goPreviousPage,
  };
}
