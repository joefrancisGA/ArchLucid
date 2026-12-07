"use client";

import { useCallback, useEffect, useState } from "react";

import { readUnreadyHealthSummary } from "@/lib/fetch-health-ready";
import {
  findCircuitBreakersEntry,
  type HealthDetailedResponse,
  type HealthReadyResponse,
  type OperatorTaskSuccessRatesResponse,
  parseCircuitGatesFromHealthEntry,
  type CircuitGateRow,
  type VersionInfoResponse,
} from "@/lib/health-dashboard-types";
import { mergeRegistrationScopeForProxy } from "@/lib/proxy-fetch-registration-scope";

import {
  ADMIN_HEALTH_CONFIG_LINT_PATH,
  ADMIN_HEALTH_CONFIGURATION_HEALTH_PATH,
  ADMIN_HEALTH_DIAGNOSTICS_PATH,
  ADMIN_HEALTH_OPERATOR_RATES_PATH,
  ADMIN_HEALTH_READY_PATH,
  ADMIN_HEALTH_VERSION_PATH,
} from "./admin-health-constants";
import type { AdminHealthConfigLintPayload, ConfigurationHealthPayload } from "./admin-health-types";
import type { AdminHealthPageViewModel } from "./admin-health-view-model";
import type { AdminHealthPageServerLoad } from "./load-admin-health-page-data";

type ProbeFailure = {
  readonly ok: false;
  readonly status?: number;
  readonly reason: string;
};

/** A successful probe result means diagnostic data is available, not that the service is ready. */
type ProbeResult<T> = { readonly ok: true; readonly data: T; readonly httpOk: boolean; readonly status: number } | ProbeFailure;

type ProbeReader<T> = {
  readonly decode?: (body: unknown) => T;
  readonly readNonSuccess?: (response: Response) => Promise<T | null>;
};

async function fetchAdminHealthProbe<T>(
  path: string,
  init: RequestInit,
  { decode = (body) => body as T, readNonSuccess }: ProbeReader<T> = {},
): Promise<ProbeResult<T>> {
  let response: Response;
  try {
    response = await fetch(path, init);
  } catch {
    return { ok: false, reason: "request failed" };
  }

  if (!response.ok) {
    try {
      const data = await readNonSuccess?.(response);
      if (data != null) return { ok: true, data, httpOk: false, status: response.status };
    } catch {
      // A decoder failure must not reject the other independent probes.
    }
    return { ok: false, status: response.status, reason: `HTTP ${response.status}` };
  }

  try {
    const body: unknown = await response.json();
    if (body === null || typeof body !== "object" || Array.isArray(body)) {
      return { ok: false, reason: "unreadable response" };
    }
    return { ok: true, data: decode(body), httpOk: true, status: response.status };
  } catch {
    return { ok: false, reason: "unreadable response" };
  }
}

function isAccessFailure(probe: ProbeFailure): boolean {
  return probe.status === 401 || probe.status === 403;
}

function decodeCircuitGates(body: unknown): CircuitGateRow[] {
  const entry = findCircuitBreakersEntry((body as HealthDetailedResponse).entries);
  return entry === null ? [] : parseCircuitGatesFromHealthEntry(entry.data);
}

export function useAdminHealthPage(loaded: AdminHealthPageServerLoad): AdminHealthPageViewModel {
  const isDemo = loaded.demo;

  const [loading, setLoading] = useState(true);
  const [ready, setReady] = useState<HealthReadyResponse | null>(null);
  const [readyError, setReadyError] = useState<string | null>(null);
  const [version, setVersion] = useState<VersionInfoResponse | null>(null);
  const [circuitNote, setCircuitNote] = useState<string | null>(null);
  const [circuitGates, setCircuitGates] = useState<CircuitGateRow[]>([]);
  const [rates, setRates] = useState<OperatorTaskSuccessRatesResponse | null>(null);
  const [ratesNote, setRatesNote] = useState<string | null>(null);
  const [configLint, setConfigLint] = useState<AdminHealthConfigLintPayload | null>(null);
  const [configLintNote, setConfigLintNote] = useState<string | null>(null);
  const [configurationHealth, setConfigurationHealth] = useState<ConfigurationHealthPayload | null>(null);
  const [configurationHealthNote, setConfigurationHealthNote] = useState<string | null>(null);
  const [lastRefreshedAt, setLastRefreshedAt] = useState<Date | null>(null);

  const refresh = useCallback(async () => {
    setLoading(true);
    setReadyError(null);
    setCircuitNote(null);
    setRatesNote(null);
    setConfigLintNote(null);
    setConfigurationHealthNote(null);

    const jsonInit = mergeRegistrationScopeForProxy({
      headers: { Accept: "application/json" },
      cache: "no-store",
    });

    try {
      // These probes answer independent questions. A failed request or unreadable body
      // must not suppress the successful probes or be reported as a readiness failure.
      const [readyRes, versionRes, healthRes, ratesRes, lintRes, configurationHealthRes] = await Promise.all([
        fetchAdminHealthProbe<HealthReadyResponse>(ADMIN_HEALTH_READY_PATH, jsonInit, {
          readNonSuccess: readUnreadyHealthSummary,
        }),
        fetchAdminHealthProbe<VersionInfoResponse>(ADMIN_HEALTH_VERSION_PATH, jsonInit),
        fetchAdminHealthProbe(ADMIN_HEALTH_DIAGNOSTICS_PATH, jsonInit, { decode: decodeCircuitGates }),
        fetchAdminHealthProbe<OperatorTaskSuccessRatesResponse>(ADMIN_HEALTH_OPERATOR_RATES_PATH, jsonInit),
        fetchAdminHealthProbe<AdminHealthConfigLintPayload>(ADMIN_HEALTH_CONFIG_LINT_PATH, jsonInit),
        fetchAdminHealthProbe<ConfigurationHealthPayload>(ADMIN_HEALTH_CONFIGURATION_HEALTH_PATH, jsonInit),
      ]);

      setReady(readyRes.ok ? readyRes.data : null);
      setReadyError(readyRes.ok ? null : `Readiness check failed (${readyRes.reason}).`);
      setVersion(versionRes.ok ? versionRes.data : null);

      if (healthRes.ok) {
        setCircuitGates(healthRes.data);
      } else {
        setCircuitGates([]);
        setCircuitNote(isAccessFailure(healthRes)
          ? "Circuit breaker detail requires an authenticated administrator session. Sign in with read access to load protective gate status."
          : `Full health report unavailable (${healthRes.reason}).`);
      }

      if (ratesRes.ok) {
        setRates(ratesRes.data);
      } else {
        setRates(null);
        setRatesNote(ratesRes.status !== undefined
          ? "Endpoint not yet available or not authorized — onboarding metrics require a successful `ReadAuthority` session."
          : `Onboarding metrics unavailable (${ratesRes.reason}).`);
      }

      setConfigLint(lintRes.ok ? lintRes.data : null);
      setConfigLintNote(lintRes.ok ? null : isAccessFailure(lintRes)
        ? "Config lint requires an Admin session — sign in with a tenant administrator account."
        : `Config lint unavailable (${lintRes.reason}).`);

      setConfigurationHealth(configurationHealthRes.ok ? configurationHealthRes.data : null);
      setConfigurationHealthNote(configurationHealthRes.ok ? null : isAccessFailure(configurationHealthRes)
        ? "Configuration probes require an Admin session — sign in with a tenant administrator account."
        : `Configuration probes unavailable (${configurationHealthRes.reason}).`);
    } finally {
      setLastRefreshedAt(new Date());
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    if (isDemo) {
      return;
    }

    void refresh();
  }, [isDemo, refresh]);

  return {
    isDemo,
    loading,
    refresh,
    ready,
    readyError,
    version,
    circuitNote,
    circuitGates,
    rates,
    ratesNote,
    configLint,
    configLintNote,
    configurationHealth,
    configurationHealthNote,
    lastRefreshedAt,
  };
}
