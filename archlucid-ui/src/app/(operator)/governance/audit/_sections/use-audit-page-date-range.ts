"use client";

import type { Dispatch, SetStateAction } from "react";
import { usePathname, useRouter, useSearchParams } from "next/navigation";
import { useCallback, useEffect, useState } from "react";

import { auditTrailDateRangePresetHrefFromSearch, parseAuditTrailDateRangePresetFromSearch } from "@/lib/governance/audit-trail-date-range-url";
import { GOVERNANCE_AUDIT_PATH } from "@/lib/governance/governance-route-paths";

import type { AuditFilterFields } from "./audit-page-helpers";
import { toDatetimeLocalInputValue } from "./audit-page-helpers";

type UseAuditPageDateRangeOptions = {
  readonly eventType: string;
  readonly correlationId: string;
  readonly actorUserId: string;
  readonly runId: string;
  readonly setFromUtc: Dispatch<SetStateAction<string>>;
  readonly setToUtc: Dispatch<SetStateAction<string>>;
  readonly runSearchForFilters: (filters: AuditFilterFields) => Promise<void>;
};

export function useAuditPageDateRange(options: UseAuditPageDateRangeOptions) {
  const {
    eventType,
    correlationId,
    actorUserId,
    runId,
    setFromUtc,
    setToUtc,
    runSearchForFilters,
  } = options;

  const router = useRouter();
  const pathname = usePathname();
  const searchParams = useSearchParams();
  const urlDatePreset = parseAuditTrailDateRangePresetFromSearch(searchParams.get("range"));
  const [auditDatePreset, setAuditDatePreset] = useState<null | "24h" | "7d">(urlDatePreset);

  useEffect(() => {
    setAuditDatePreset(urlDatePreset);

    if (urlDatePreset === null) {
      return;
    }

    const hours = urlDatePreset === "24h" ? 24 : 168;
    const fromStr = toDatetimeLocalInputValue(new Date(Date.now() - hours * 3600 * 1000));

    setFromUtc(fromStr);
    setToUtc("");
  }, [setFromUtc, setToUtc, urlDatePreset]);

  const runDateRangeSearch = useCallback(
    (fromUtc: string, toUtc: string) => runSearchForFilters({
      eventType, fromUtc, toUtc, correlationId, actorUserId, runId,
    }),
    [actorUserId, correlationId, eventType, runId, runSearchForFilters],
  );

  const applyAuditDatePreset = useCallback(
    async (preset: "24h" | "7d") => {
      const hours = preset === "24h" ? 24 : 168;
      const fromStr = toDatetimeLocalInputValue(new Date(Date.now() - hours * 3600 * 1000));

      setAuditDatePreset(preset);
      setFromUtc(fromStr);
      setToUtc("");
      router.replace(
        auditTrailDateRangePresetHrefFromSearch(searchParams.toString(), preset, pathname ?? GOVERNANCE_AUDIT_PATH),
        { scroll: false },
      );
      await runDateRangeSearch(fromStr, "");
    },
    [pathname, router, runDateRangeSearch, searchParams, setFromUtc, setToUtc],
  );

  const clearDateRangeAndSearch = useCallback(async () => {
    setAuditDatePreset(null);
    setFromUtc("");
    setToUtc("");
    router.replace(
      auditTrailDateRangePresetHrefFromSearch(searchParams.toString(), null, pathname ?? GOVERNANCE_AUDIT_PATH),
      { scroll: false },
    );
    await runDateRangeSearch("", "");
  }, [pathname, router, runDateRangeSearch, searchParams, setFromUtc, setToUtc]);

  return {
    auditDatePreset,
    setAuditDatePreset,
    applyAuditDatePreset,
    clearDateRangeAndSearch,
  };
}
