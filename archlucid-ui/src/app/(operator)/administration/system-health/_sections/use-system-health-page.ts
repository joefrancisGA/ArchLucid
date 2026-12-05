"use client";

import { useCallback, useEffect, useRef, useState } from "react";

import type { HealthReadyResponse, VersionInfoResponse } from "@/lib/health-dashboard-types";
import { fetchHealthLive } from "@/lib/fetch-health-live";
import { HEALTH_READY_PATH, HEALTH_VERSION_PATH } from "@/lib/health-endpoint-paths";
import { isBuyerPolishedOperatorShellEnv, isNextPublicDemoMode, isOperatorExperienceFullShellEnv } from "@/lib/demo-ui-env";
import { isShowSystemAdministrationNavEnabled } from "@/lib/features";
import { mergeRegistrationScopeForProxy } from "@/lib/proxy-fetch-registration-scope";
import { buildCriticalDependencyRows } from "@/lib/system-health-critical-dependencies";
import { isStaticDemoPayloadFallbackEnabled } from "@/lib/operator/operator-static-demo";

import type { SystemHealthPageViewModel, SystemHealthStatusTransition } from "./system-health-page-view-model";

const DEMO_REFRESH_DELAY_MS = 350;

function isBuyerDemoSystemHealthShell(): boolean {
  return isBuyerPolishedOperatorShellEnv() && !isOperatorExperienceFullShellEnv();
}

const SYSTEM_HEALTH_POLL_INTERVAL_MS = 60_000;

async function fetchReadyStatus(init: RequestInit): Promise<HealthReadyResponse> {
  const response = await fetch(HEALTH_READY_PATH, init);
  if (!response.ok) {
    throw new Error(`Readiness check failed (HTTP ${response.status}).`);
  }
  return (await response.json()) as HealthReadyResponse;
}

async function fetchVersionStatus(init: RequestInit): Promise<VersionInfoResponse | null> {
  const response = await fetch(HEALTH_VERSION_PATH, init);
  return response.ok ? (await response.json()) as VersionInfoResponse : null;
}

export function useSystemHealthPage(): SystemHealthPageViewModel {
  const showDemoWorkspaceDashboard = isBuyerDemoSystemHealthShell();
  const isStaticDemo =
    isNextPublicDemoMode() || isStaticDemoPayloadFallbackEnabled() || showDemoWorkspaceDashboard;

  const [loading, setLoading] = useState(showDemoWorkspaceDashboard ? false : !isStaticDemo);
  const [liveOk, setLiveOk] = useState(false);
  const [liveStatus, setLiveStatus] = useState("Unknown");
  const [ready, setReady] = useState<HealthReadyResponse | null>(null);
  const [readyError, setReadyError] = useState<string | null>(null);
  const [version, setVersion] = useState<VersionInfoResponse | null>(null);
  const [lastRefreshedAt, setLastRefreshedAt] = useState<Date | null>(
    showDemoWorkspaceDashboard ? new Date() : null,
  );
  const [statusTransitions, setStatusTransitions] = useState<readonly SystemHealthStatusTransition[]>([]);
  const lastOverallStatusRef = useRef<string | null>(null);

  const refreshLiveHealth = useCallback(async () => {
    setLoading(true);
    setReadyError(null);

    const jsonInit = mergeRegistrationScopeForProxy({
      headers: { Accept: "application/json" },
      cache: "no-store",
    });

    try {
      const [liveResult, readyResult, versionResult] = await Promise.allSettled([
        fetchHealthLive(),
        fetchReadyStatus(jsonInit),
        fetchVersionStatus(jsonInit),
      ]);

      const live = liveResult.status === "fulfilled" ? liveResult.value : null;
      setLiveOk(live?.ok ?? false);
      setLiveStatus(live?.body?.status?.trim() || (live?.ok ? "Healthy" : "Unavailable"));

      if (readyResult.status === "fulfilled") {
        const readyPayload = readyResult.value;
        const nextOverall = readyPayload.status?.trim() || "Unknown";

        if (lastOverallStatusRef.current !== null && lastOverallStatusRef.current !== nextOverall) {
          setStatusTransitions((current) => [
            ...current,
            {
              at: new Date(),
              message: `Overall readiness changed from ${lastOverallStatusRef.current} to ${nextOverall}.`,
            },
          ].slice(-5));
        }

        lastOverallStatusRef.current = nextOverall;
        setReady(readyPayload);
      } else {
        setReady(null);
        const error: unknown = readyResult.reason;
        setReadyError(error instanceof Error ? error.message : String(error));
      }

      setVersion(versionResult.status === "fulfilled" ? versionResult.value : null);
    } finally {
      setLastRefreshedAt(new Date());
      setLoading(false);
    }
  }, []);

  const refreshDemoHealth = useCallback(async () => {
    setLoading(true);

    await new Promise<void>((resolve) => {
      window.setTimeout(resolve, DEMO_REFRESH_DELAY_MS);
    });

    setLastRefreshedAt(new Date());
    setLoading(false);
  }, []);

  const refresh = useCallback(async () => {
    if (showDemoWorkspaceDashboard) {
      await refreshDemoHealth();
      return;
    }

    if (isStaticDemo) {
      return;
    }

    await refreshLiveHealth();
  }, [isStaticDemo, refreshDemoHealth, refreshLiveHealth, showDemoWorkspaceDashboard]);

  useEffect(() => {
    if (showDemoWorkspaceDashboard || isStaticDemo) {
      return;
    }

    void refreshLiveHealth();
  }, [isStaticDemo, refreshLiveHealth, showDemoWorkspaceDashboard]);

  useEffect(() => {
    if (showDemoWorkspaceDashboard || isStaticDemo) {
      return;
    }

    const intervalId = window.setInterval(() => {
      if (document.visibilityState === "visible") {
        void refreshLiveHealth();
      }
    }, SYSTEM_HEALTH_POLL_INTERVAL_MS);

    return () => {
      window.clearInterval(intervalId);
    };
  }, [isStaticDemo, refreshLiveHealth, showDemoWorkspaceDashboard]);

  const criticalDependencies = buildCriticalDependencyRows(ready?.entries ?? []);

  return {
    loading,
    liveOk,
    liveStatus,
    ready,
    readyError,
    version,
    criticalDependencies,
    refresh,
    lastRefreshedAt,
    statusTransitions,
    showDemoWorkspaceDashboard,
    showTechnicalDetails: isShowSystemAdministrationNavEnabled(),
  };
}
