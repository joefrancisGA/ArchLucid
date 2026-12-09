"use client";

import { usePathname, useRouter, useSearchParams } from "next/navigation";
import { useCallback, useEffect, useMemo, useRef, useState } from "react";

import { canActOnRiskException } from "./risk-exception-status";

import { useOperateCapability } from "@/hooks/use-operate-capability";
import { useWorkingFindingInspectHrefOptions } from "@/hooks/use-working-finding-inspect-href-options";
import {
  defaultRiskExceptionExpiresAtUtc,
  listRiskExceptions,
  type RiskExceptionRecord,
} from "@/lib/api/governance-stickiness-api";
import { isLivelihoodMutation401RedirectError } from "@/lib/auth/livelihood-mutation-401-resume";
import {
  renewRiskExceptionWith401Resume,
  revokeRiskExceptionWith401Resume,
} from "@/lib/auth/livelihood-mutation-401-resume-wrappers";
import { toApiLoadFailure } from "@/lib/api-load-failure";
import {
  defaultRiskExceptionRenewOpenedExpiryUtc,
  riskExceptionRenewHasUnsavedEdits,
} from "@/lib/risk-exception-renew-unsaved";

import { riskExceptionMutationBlockedReason } from "@/lib/governance/risk-exception-mutation-blocked-reason";
import { GOVERNANCE_EXCEPTIONS_PATH } from "@/lib/governance/governance-route-paths";
import {
  parseRiskExceptionRenewIdFromSearch,
  parseRiskExceptionRevokeIdFromSearch,
  riskExceptionsRenewRevokeHrefFromSearch,
} from "@/lib/governance/risk-exceptions-renew-revoke-url";
import { resolveRiskExceptionsTriageFirstExpiring } from "@/lib/governance/resolve-risk-exceptions-triage-first-expiring";
import {
  resolveContinueLastRiskException,
  writeRiskExceptionLastViewedId,
} from "@/lib/resolve-continue-last-risk-exception";
import {
  resolveRiskExceptionsRenewEmphasizedStepId,
  resolveRiskExceptionsRenewSteps,
} from "@/lib/risk-exceptions-renew-checklist";
import { whyDisabledEnterpriseMutationControl } from "@/lib/why-disabled-cta";
import {
  LivelihoodDocumentGuardDialog,
  useLivelihoodDocumentGuards,
} from "@/hooks/use-livelihood-document-guards";

import {
  matchesRiskExceptionRunScope,
  riskExceptionsLoadFailureMessage,
  sortByExpiryAsc,
} from "./risk-exceptions-client-helpers";
import { resolveRiskExceptionDisplayStatus } from "./risk-exception-status";

export type UseRiskExceptionsClientResult = {
  readonly scopedRunId: string;
  readonly scopedRunFilterActive: boolean;
  readonly canMutate: boolean;
  readonly mutationDisabledHintId: string;
  readonly mutationDisabledReason: ReturnType<typeof whyDisabledEnterpriseMutationControl> | null;
  readonly records: RiskExceptionRecord[];
  readonly scopedRecords: RiskExceptionRecord[];
  readonly loadError: string | null;
  readonly busyId: string | null;
  readonly renewingId: string | null;
  readonly setRenewingId: (id: string | null) => void;
  readonly renewExpiresAtUtc: string;
  readonly setRenewExpiresAtUtc: React.Dispatch<React.SetStateAction<string>>;
  readonly renewRationale: string;
  readonly setRenewRationale: React.Dispatch<React.SetStateAction<string>>;
  readonly hasUnsavedRenewEdits: boolean;
  readonly documentGuards: ReturnType<typeof useLivelihoodDocumentGuards>;
  readonly pendingRevoke: RiskExceptionRecord | null;
  readonly setPendingRevoke: React.Dispatch<React.SetStateAction<RiskExceptionRecord | null>>;
  readonly loading: boolean;
  readonly retryingLoad: boolean;
  readonly handleRetryLoad: () => void;
  readonly expiringSoonCount: number;
  readonly triageFirstExpiringTarget: ReturnType<typeof resolveRiskExceptionsTriageFirstExpiring>;
  readonly continueLastException: ReturnType<typeof resolveContinueLastRiskException>;
  readonly riskExceptionsRenewChecklistSteps: ReturnType<typeof resolveRiskExceptionsRenewSteps>;
  readonly riskExceptionsRenewChecklistEmphasizedStepId: ReturnType<typeof resolveRiskExceptionsRenewEmphasizedStepId>;
  readonly onPickReviewForRenew: (reviewId: string) => void;
  readonly submitRenew: (record: RiskExceptionRecord) => Promise<void>;
  readonly submitRevoke: (record: RiskExceptionRecord) => Promise<void>;
  readonly onTriageExtend: (riskExceptionId: string) => void;
  readonly onContinueLastOpen: (riskExceptionId: string) => void;
  readonly onStartRenew: (riskExceptionId: string) => void;
  readonly lifecycleDetailId: string | null;
  readonly onToggleLifecycleDetail: (riskExceptionId: string) => void;
};

export function useRiskExceptionsClient(): UseRiskExceptionsClientResult {
  const router = useRouter();
  const pathname = usePathname() ?? GOVERNANCE_EXCEPTIONS_PATH;
  const searchParams = useSearchParams();
  const livelihoodReturnPath =
    searchParams.toString().length > 0 ? `${pathname}?${searchParams.toString()}` : pathname;
  const scopedRunId = (searchParams.get("runId") ?? "").trim();
  const urlRenewId = parseRiskExceptionRenewIdFromSearch(searchParams.get("renewId"));
  const urlRevokeId = parseRiskExceptionRevokeIdFromSearch(searchParams.get("revokeId"));
  const scopedRunFilterActive = scopedRunId.length > 0;
  const inspectHrefOptions = useWorkingFindingInspectHrefOptions();
  const canMutate = useOperateCapability();
  const mutationDisabledHintId = "risk-exceptions-mutate-disabled-hint";
  const mutationDisabledReason = canMutate ? null : whyDisabledEnterpriseMutationControl();
  const [records, setRecords] = useState<RiskExceptionRecord[]>([]);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [busyId, setBusyId] = useState<string | null>(null);
  const [renewingId, setRenewingId] = useState<string | null>(null);
  const renewalDraftId = useRef<string | null>(null);
  const [renewExpiresAtUtc, setRenewExpiresAtUtc] = useState(defaultRiskExceptionExpiresAtUtc());
  const [renewOpenedExpiryUtc, setRenewOpenedExpiryUtc] = useState(defaultRiskExceptionRenewOpenedExpiryUtc());
  const [renewRationale, setRenewRationale] = useState("");
  const [pendingRevoke, setPendingRevoke] = useState<RiskExceptionRecord | null>(null);
  const [lifecycleDetailId, setLifecycleDetailId] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);
  const [retryingLoad, setRetryingLoad] = useState(false);
  const [reloadToken, setReloadToken] = useState(0);
  const [expiryClock, setExpiryClock] = useState(0);

  useEffect(() => {
    const now = Date.now();
    let next = Number.POSITIVE_INFINITY;
    for (const row of records) {
      if (canActOnRiskException(row, now)) next = Math.min(next, Date.parse(row.expiresAtUtc));
    }
    if (!Number.isFinite(next)) return;
    const timeout = window.setTimeout(() => setExpiryClock((previous) => previous + 1),
      Math.min(2_147_483_647, next - now));
    return () => window.clearTimeout(timeout);
  }, [records, expiryClock]);

  const syncRenewRevokeToUrl = useCallback(
    (renewId: string | null, revokeId: string | null) => {
      router.replace(
        riskExceptionsRenewRevokeHrefFromSearch(
          searchParams.toString(),
          { renewId, revokeId },
          pathname,
        ),
        { scroll: false },
      );
    },
    [pathname, router, searchParams],
  );

  const resetRenewalDraft = useCallback((id: string | null) => {
    const openedExpiry = defaultRiskExceptionRenewOpenedExpiryUtc();
    renewalDraftId.current = id;
    setRenewingId(id);
    setRenewExpiresAtUtc(openedExpiry);
    setRenewOpenedExpiryUtc(openedExpiry);
    setRenewRationale("");
  }, []);

  const setRenewingIdWithUrl = useCallback(
    (id: string | null) => {
      if (id !== null && !records.some((row) => row.riskExceptionId === id && canActOnRiskException(row))) {
        return;
      }

      if (renewalDraftId.current !== id) {
        resetRenewalDraft(id);
      }

      syncRenewRevokeToUrl(id, pendingRevoke?.riskExceptionId ?? null);
    },
    [pendingRevoke?.riskExceptionId, records, resetRenewalDraft, syncRenewRevokeToUrl],
  );

  const setPendingRevokeWithUrl = useCallback(
    (value: React.SetStateAction<RiskExceptionRecord | null>) => {
      setPendingRevoke((current) => {
        const next = typeof value === "function" ? value(current) : value;
        if (next !== null && !records.some((row) => row.riskExceptionId === next.riskExceptionId && canActOnRiskException(row))) {
          return current;
        }
        syncRenewRevokeToUrl(renewingId, next?.riskExceptionId ?? null);

        return next;
      });
    },
    [records, renewingId, syncRenewRevokeToUrl],
  );

  const urlRenewAvailable = records.some((row) => row.riskExceptionId === urlRenewId && canActOnRiskException(row));
  useEffect(() => {
    const nextId = urlRenewAvailable ? urlRenewId : null;
    if (renewalDraftId.current !== nextId) {
      resetRenewalDraft(nextId);
    }
  }, [resetRenewalDraft, urlRenewAvailable, urlRenewId]);

  useEffect(() => {
    if (urlRevokeId.length > 0) {
      const record = records.find((row) => row.riskExceptionId === urlRevokeId && canActOnRiskException(row)) ?? null;

      if (record !== null) {
        setPendingRevoke(record);
      }
    }
  }, [records, urlRevokeId]);

  useEffect(() => {
    if (records.length === 0) return;
    const canAct = (id: string | null) => id === null ||
      records.some((row) => row.riskExceptionId === id && canActOnRiskException(row));
    const renew = canAct(renewingId) ? renewingId : null;
    const revokeId = pendingRevoke?.riskExceptionId ?? null;
    const revoke = canAct(revokeId) ? revokeId : null;
    if (renew === renewingId && revoke === revokeId) return;
    if (renew !== renewingId) resetRenewalDraft(null);
    if (revoke !== revokeId) setPendingRevoke(null);
    syncRenewRevokeToUrl(renew, revoke);
  }, [expiryClock, records, pendingRevoke, renewingId, resetRenewalDraft, syncRenewRevokeToUrl]);

  const reload = useCallback(async (): Promise<void> => {
    const rows = await listRiskExceptions();
    setRecords(sortByExpiryAsc(rows));
  }, []);

  const retryLoad = useCallback(() => {
    setLoadError(null);
    setReloadToken((value) => value + 1);
  }, []);

  const handleRetryLoad = useCallback(() => {
    setRetryingLoad(true);
    retryLoad();
  }, [retryLoad]);

  useEffect(() => {
    let canceled = false;

    void (async () => {
      setLoading(true);
      setLoadError(null);

      try {
        await reload();
      } catch (error: unknown) {
        if (!canceled) {
          setLoadError(riskExceptionsLoadFailureMessage(error));
        }
      } finally {
        if (!canceled) {
          setLoading(false);
          setRetryingLoad(false);
        }
      }
    })();

    return () => {
      canceled = true;
    };
  }, [reload, reloadToken]);

  const scopedRecords = useMemo(
    () => records.filter((record) => matchesRiskExceptionRunScope(record, scopedRunId)),
    [records, scopedRunId],
  );

  const expiringSoonCount = useMemo(
    () => scopedRecords.filter((row) => resolveRiskExceptionDisplayStatus(row) === "expiring-soon").length,
    [scopedRecords],
  );
  const triageFirstExpiringTarget = useMemo(
    () => (scopedRunFilterActive ? resolveRiskExceptionsTriageFirstExpiring(scopedRecords) : null),
    [scopedRecords, scopedRunFilterActive],
  );
  const continueLastException = useMemo(
    () => (scopedRunFilterActive ? resolveContinueLastRiskException(scopedRecords, inspectHrefOptions) : null),
    [inspectHrefOptions, scopedRecords, scopedRunFilterActive],
  );
  const riskExceptionsRenewChecklistSteps = resolveRiskExceptionsRenewSteps({
    reviewPicked: scopedRunFilterActive,
    expiringReviewed: scopedRunFilterActive && (expiringSoonCount === 0 || triageFirstExpiringTarget === null),
    renewReady: scopedRunFilterActive && scopedRecords.length > 0 && !loading,
  });
  const riskExceptionsRenewChecklistEmphasizedStepId = resolveRiskExceptionsRenewEmphasizedStepId({
    reviewPicked: scopedRunFilterActive,
    expiringReviewed: scopedRunFilterActive && (expiringSoonCount === 0 || triageFirstExpiringTarget === null),
    renewReady: scopedRunFilterActive && scopedRecords.length > 0 && !loading,
  });

  const onPickReviewForRenew = useCallback(
    (reviewId: string) => {
      const trimmed = reviewId.trim();

      if (trimmed.length === 0) {
        return;
      }

      const params = new URLSearchParams(searchParams.toString());
      params.set("runId", trimmed);
      router.replace(`${GOVERNANCE_EXCEPTIONS_PATH}?${params.toString()}`, { scroll: false });
    },
    [router, searchParams],
  );

  const submitRenew = useCallback(
    async (record: RiskExceptionRecord): Promise<void> => {
      if (!canMutate || !records.some((row) => row.riskExceptionId === record.riskExceptionId && canActOnRiskException(row))) {
        return;
      }

      if (!Number.isFinite(Date.parse(renewExpiresAtUtc))) {
        setLoadError("Enter a valid renewal expiry date and time.");
        return;
      }

      setBusyId(record.riskExceptionId);
      setLoadError(null);
      writeRiskExceptionLastViewedId(record.riskExceptionId);

      try {
        await renewRiskExceptionWith401Resume(
          record.riskExceptionId,
          {
            expiresAtUtc: renewExpiresAtUtc,
            rationale: renewRationale.trim().length > 0 ? renewRationale.trim() : undefined,
          },
          { returnPath: livelihoodReturnPath },
        );

        resetRenewalDraft(null);
        syncRenewRevokeToUrl(null, pendingRevoke?.riskExceptionId ?? null);
        await reload();
      } catch (error: unknown) {
        if (isLivelihoodMutation401RedirectError(error)) {
          return;
        }

        const failure = toApiLoadFailure(error);
        setLoadError(
          riskExceptionMutationBlockedReason(failure)
            ?? (error instanceof Error ? error.message : "Failed to renew risk exception."),
        );
      } finally {
        setBusyId(null);
      }
    },
    [canMutate, livelihoodReturnPath, records, renewExpiresAtUtc, renewRationale, reload, resetRenewalDraft, pendingRevoke?.riskExceptionId, syncRenewRevokeToUrl],
  );

  const submitRevoke = useCallback(
    async (record: RiskExceptionRecord): Promise<void> => {
      if (!canMutate || !records.some((row) => row.riskExceptionId === record.riskExceptionId && canActOnRiskException(row))) {
        return;
      }

      setBusyId(record.riskExceptionId);
      setLoadError(null);
      writeRiskExceptionLastViewedId(record.riskExceptionId);

      try {
        await revokeRiskExceptionWith401Resume(record.riskExceptionId, {
          returnPath: livelihoodReturnPath,
        });
        setPendingRevoke(null);
        syncRenewRevokeToUrl(renewingId, null);
        await reload();
      } catch (error: unknown) {
        if (isLivelihoodMutation401RedirectError(error)) {
          return;
        }

        const failure = toApiLoadFailure(error);
        setLoadError(
          riskExceptionMutationBlockedReason(failure)
            ?? (error instanceof Error ? error.message : "Failed to revoke risk exception."),
        );
      } finally {
        setBusyId(null);
      }
    },
    [canMutate, livelihoodReturnPath, records, reload, renewingId, syncRenewRevokeToUrl],
  );

  const onTriageExtend = useCallback((riskExceptionId: string) => {
    setRenewingIdWithUrl(riskExceptionId);
    document
      .querySelector(`[data-risk-exception-id="${riskExceptionId}"]`)
      ?.scrollIntoView({ behavior: "smooth", block: "center" });
  }, [setRenewingIdWithUrl]);

  const onContinueLastOpen = useCallback((riskExceptionId: string) => {
    writeRiskExceptionLastViewedId(riskExceptionId);
    document
      .querySelector(`[data-risk-exception-id="${riskExceptionId}"]`)
      ?.scrollIntoView({ behavior: "smooth", block: "center" });
  }, []);

  const onStartRenew = useCallback((riskExceptionId: string) => {
    setRenewingIdWithUrl(riskExceptionId);
    setLifecycleDetailId(riskExceptionId);
  }, [setRenewingIdWithUrl]);

  const onToggleLifecycleDetail = useCallback((riskExceptionId: string) => {
    setLifecycleDetailId((current) => (current === riskExceptionId ? null : riskExceptionId));
  }, []);

  const hasUnsavedRenewEdits = riskExceptionRenewHasUnsavedEdits(
    renewingId,
    renewExpiresAtUtc,
    renewRationale,
    renewOpenedExpiryUtc,
  );
  const documentGuards = useLivelihoodDocumentGuards({ when: hasUnsavedRenewEdits });

  return {
    scopedRunId,
    scopedRunFilterActive,
    canMutate,
    mutationDisabledHintId,
    mutationDisabledReason,
    records,
    scopedRecords,
    loadError,
    busyId,
    renewingId,
    setRenewingId: setRenewingIdWithUrl,
    renewExpiresAtUtc,
    setRenewExpiresAtUtc,
    renewRationale,
    setRenewRationale,
    hasUnsavedRenewEdits,
    documentGuards,
    pendingRevoke: pendingRevoke !== null && records.some(
      (row) => row.riskExceptionId === pendingRevoke.riskExceptionId && canActOnRiskException(row))
      ? pendingRevoke : null,
    setPendingRevoke: setPendingRevokeWithUrl,
    loading,
    retryingLoad,
    handleRetryLoad,
    expiringSoonCount,
    triageFirstExpiringTarget,
    continueLastException,
    riskExceptionsRenewChecklistSteps,
    riskExceptionsRenewChecklistEmphasizedStepId,
    onPickReviewForRenew,
    submitRenew,
    submitRevoke,
    onTriageExtend,
    onContinueLastOpen,
    onStartRenew,
    lifecycleDetailId,
    onToggleLifecycleDetail,
  };
}
