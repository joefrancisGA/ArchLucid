"use client";

import { useCallback, useEffect, useLayoutEffect, useRef, useState, type Dispatch, type RefObject, type SetStateAction } from "react";

import {
  fetchTenantAuthDomainEnforcementReadiness,
  fetchTenantAuthDomainRecoveryAdmins,
  fetchTenantAuthDomains,
  type TenantAuthDomainEnforcementReadiness,
  type TenantAuthDomainRecord,
  type TenantAuthDomainRecoveryAdminRecord,
} from "@/lib/admin-auth-domains-api";
import {
  AUTH_DOMAINS_JOURNEY_SECTION_IDS,
  AUTH_DOMAINS_LIST_LOAD_ERROR_SUMMARY,
  AUTH_DOMAINS_LIST_LOAD_RECOVERY,
  AUTH_DOMAINS_MUTATION_ERROR_SUMMARY,
  AUTH_DOMAINS_MUTATION_RECOVERY,
  resolveAuthDomainsCurrentWorkspaceLabel,
  type AuthDomainsJourneyStepId,
} from "@/lib/auth-domains-page-copy";
import { readOperatorScopeFromStorage } from "@/lib/operator/operator-scope-storage";

export type AuthDomainsRefreshOptions = {
  readonly surfaceError?: boolean;
};

export type AuthDomainsInlineError = {
  readonly summary: string;
  readonly recovery: typeof AUTH_DOMAINS_MUTATION_RECOVERY;
};

type UseAuthDomainsPageRefreshParams = {
  readonly selectedDomain: string | null;
  readonly setDomains: Dispatch<SetStateAction<TenantAuthDomainRecord[]>>;
  readonly setLoading: Dispatch<SetStateAction<boolean>>;
  readonly setErrorState: Dispatch<SetStateAction<AuthDomainsInlineError | null>>;
  readonly setCurrentWorkspaceLabel: Dispatch<SetStateAction<string | null>>;
  readonly pendingJourneyScrollRef: RefObject<AuthDomainsJourneyStepId | null>;
};

const EMPTY_RECOVERY_ADMINS: TenantAuthDomainRecoveryAdminRecord[] = [];

function useSelectedDomainRead<T>(
  selectedDomain: string | null,
  fetchValue: (domain: string) => Promise<T>,
  empty: T,
  setErrorState: UseAuthDomainsPageRefreshParams["setErrorState"],
) {
  const [snapshot, setSnapshot] = useState<{ domain: string; value: T } | null>(null);
  const currentDomain = useRef(selectedDomain);
  const generation = useRef(0);

  useLayoutEffect(() => {
    currentDomain.current = selectedDomain;
    return () => {
      currentDomain.current = null;
      generation.current += 1;
    };
  }, [selectedDomain]);

  const refresh = useCallback(async (domain: string, options?: AuthDomainsRefreshOptions) => {
    if (currentDomain.current !== domain) {
      return;
    }
    const request = ++generation.current;
    const isCurrent = () => currentDomain.current === domain && generation.current === request;

    try {
      const value = await fetchValue(domain);
      if (isCurrent()) {
        setSnapshot({ domain, value });
      }
    } catch (error) {
      if (!isCurrent()) {
        return;
      }
      setSnapshot({ domain, value: empty });
      if (options?.surfaceError) {
        setErrorState({
          summary: AUTH_DOMAINS_MUTATION_ERROR_SUMMARY,
          recovery: AUTH_DOMAINS_MUTATION_RECOVERY,
        });
        throw error;
      }
    }
  }, [empty, fetchValue, setErrorState]);

  return {
    value: snapshot !== null && snapshot.domain === selectedDomain ? snapshot.value : empty,
    refresh,
  };
}

function focusJourneySection(stepId: AuthDomainsJourneyStepId): void {
  const target = document.getElementById(AUTH_DOMAINS_JOURNEY_SECTION_IDS[stepId]);

  if (target === null) {
    return;
  }

  target.scrollIntoView({ behavior: "smooth", block: "start" });

  if (typeof target.focus === "function") {
    target.focus({ preventScroll: true });
  }
}

export function useAuthDomainsPageRefresh(params: UseAuthDomainsPageRefreshParams) {
  const {
    selectedDomain,
    setDomains,
    setLoading,
    setErrorState,
    setCurrentWorkspaceLabel,
    pendingJourneyScrollRef,
  } = params;

  const refreshDomains = useCallback(async () => {
    setLoading(true);
    setErrorState(null);

    try {
      const rows = await fetchTenantAuthDomains();
      setDomains(rows);
    } catch {
      setErrorState({
        summary: AUTH_DOMAINS_LIST_LOAD_ERROR_SUMMARY,
        recovery: AUTH_DOMAINS_LIST_LOAD_RECOVERY,
      });
    } finally {
      setLoading(false);
    }
  }, [setDomains, setErrorState, setLoading]);

  const { value: recoveryAdmins, refresh: refreshRecoveryAdmins } = useSelectedDomainRead(
    selectedDomain,
    fetchTenantAuthDomainRecoveryAdmins,
    EMPTY_RECOVERY_ADMINS,
    setErrorState,
  );
  const { value: readiness, refresh: refreshReadiness } = useSelectedDomainRead<TenantAuthDomainEnforcementReadiness | null>(
    selectedDomain,
    fetchTenantAuthDomainEnforcementReadiness,
    null,
    setErrorState,
  );

  // Scope is browser-persisted, so it is absent during the server render. Reading it after mount
  // keeps the first client paint byte-identical to the server markup instead of tripping hydration.
  useEffect(() => {
    setCurrentWorkspaceLabel(resolveAuthDomainsCurrentWorkspaceLabel(readOperatorScopeFromStorage()));
  }, [setCurrentWorkspaceLabel]);

  useEffect(() => {
    void refreshDomains();
  }, [refreshDomains]);

  useEffect(() => {
    if (selectedDomain === null) {
      return;
    }

    void refreshRecoveryAdmins(selectedDomain);
    void refreshReadiness(selectedDomain);
  }, [refreshReadiness, refreshRecoveryAdmins, selectedDomain]);

  useEffect(() => {
    if (pendingJourneyScrollRef.current === null || selectedDomain === null) {
      return;
    }

    const stepId = pendingJourneyScrollRef.current;
    pendingJourneyScrollRef.current = null;

    requestAnimationFrame(() => {
      focusJourneySection(stepId);
    });
  }, [pendingJourneyScrollRef, selectedDomain]);

  return {
    recoveryAdmins,
    readiness,
    refreshDomains,
    refreshRecoveryAdmins,
    refreshReadiness,
  };
}
