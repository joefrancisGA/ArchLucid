"use client";

import { createContext, useCallback, useContext, useMemo, useState, type ReactNode } from "react";

import { useSponsorDashboardBundleQuery } from "@/hooks/use-sponsor-dashboard-bundle-query";
import { toApiLoadFailure } from "@/lib/api-load-failure";
import { sponsorDashboardBundleBlockedReason } from "@/lib/roi/sponsor-dashboard-bundle-blocked-reason";
import type { SponsorRoiSummary } from "@/lib/sponsor-report-markdown";
import type { ComplianceDriftTrendPoint } from "@/types/governance-dashboard";

export type SponsorDashboardData = {
  summary: SponsorRoiSummary | null;
  summaryLoading: boolean;
  summaryWaitingForConnection: boolean;
  summaryError: string | null;
  driftPoints: ComplianceDriftTrendPoint[];
  driftLoading: boolean;
  driftError: boolean;
  refreshing: boolean;
  lastRefreshedAt: Date | null;
  refreshDashboard: () => Promise<void>;
};

const SponsorDashboardDataContext = createContext<SponsorDashboardData | undefined>(undefined);

/** Loads sponsor dashboard bundle once; children read via `useSponsorDashboardData()`. */
export function SponsorDashboardDataProvider({ children }: { children: ReactNode }): React.JSX.Element {
  const bundleQuery = useSponsorDashboardBundleQuery();
  const [refreshing, setRefreshing] = useState(false);
  const { dataUpdatedAt, isEnabled, refetch } = bundleQuery;
  const lastRefreshedAt = useMemo(
    () => dataUpdatedAt > 0 ? new Date(dataUpdatedAt) : null,
    [dataUpdatedAt],
  );

  const summary = bundleQuery.data?.sponsorReport ?? null;
  const summaryLoading =
    bundleQuery.isPending ||
    (summary === null && !bundleQuery.isFetched);
  const summaryWaitingForConnection = summary === null && bundleQuery.fetchStatus === "paused";
  const summaryError =
    bundleQuery.isError
      ? (() => {
          const failure = toApiLoadFailure(bundleQuery.error);
          const blockedReason = sponsorDashboardBundleBlockedReason(failure);

          return blockedReason ?? failure.message;
        })()
      : null;

  const driftPoints = useMemo(
    () => bundleQuery.data?.complianceDriftTrend ?? [],
    [bundleQuery.data?.complianceDriftTrend],
  );
  const driftLoading =
    bundleQuery.isPending ||
    bundleQuery.isFetching ||
    (driftPoints.length === 0 && !bundleQuery.isFetched);
  const driftError = bundleQuery.isError;

  const refreshDashboard = useCallback(async () => {
    if (!isEnabled) {
      return;
    }

    setRefreshing(true);

    try {
      await refetch();
    } finally {
      setRefreshing(false);
    }
  }, [isEnabled, refetch]);

  const value = useMemo<SponsorDashboardData>(
    () => ({
      summary,
      summaryLoading,
      summaryWaitingForConnection,
      summaryError,
      driftPoints,
      driftLoading,
      driftError,
      refreshing,
      lastRefreshedAt,
      refreshDashboard,
    }),
    [
      summary,
      summaryLoading,
      summaryWaitingForConnection,
      summaryError,
      driftPoints,
      driftLoading,
      driftError,
      refreshing,
      lastRefreshedAt,
      refreshDashboard,
    ],
  );

  return (
    <SponsorDashboardDataContext.Provider value={value}>
      {children}
    </SponsorDashboardDataContext.Provider>
  );
}

/** Must be called inside `SponsorDashboardDataProvider`. */
export function useSponsorDashboardData(): SponsorDashboardData {
  const ctx = useContext(SponsorDashboardDataContext);

  if (ctx === undefined) {
    throw new Error("useSponsorDashboardData must be used within SponsorDashboardDataProvider");
  }

  return ctx;
}
