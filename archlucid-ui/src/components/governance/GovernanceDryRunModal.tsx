"use client";
import { formatInventoryShowingLine } from "@/lib/inventory-showing-count";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { cn } from "@/lib/utils";

import { useCallback, useEffect, useRef, useState } from "react";
import { usePathname, useRouter, useSearchParams } from "next/navigation";

import { Button } from "@/components/ui/button";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
  DialogTrigger,
} from "@/components/ui/dialog";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { dryRunPolicyPack } from "@/lib/api";
import { toApiLoadFailure } from "@/lib/api-load-failure";
import { policyPackDryRunMutationBlockedReason } from "@/lib/policy/policy-pack-dry-run-mutation-blocked-reason";
import {
  buildPolicyPackSimulationSummary,
  type PolicyPackSimulationSummary,
} from "@/lib/policy/policy-pack-dry-run-summary";
import {
  parsePolicyPackDryRunConfirmOpenFromSearch,
  policyPackDryRunConfirmHrefFromSearch,
} from "@/lib/policy/policy-pack-dry-run-confirm-url";
import { GOVERNANCE_POLICY_PACKS_PATH } from "@/lib/governance/governance-route-paths";
import {
  POLICY_PACK_DRY_RUN_DEFAULT_PAGE_SIZE,
  POLICY_PACK_DRY_RUN_MAX_PAGE_SIZE,
  type PolicyPackDryRunResponse,
} from "@/types/policy-pack-dry-run";

export interface GovernanceDryRunModalProps {
  policyPackId: string;
}

/**
 * Policy dry-run / what-if modal: lets an operator simulate proposed threshold changes
 * against a list of historic review ids without committing anything. The default page size is
 * fixed at 20 (owner Q38) and the API will clamp anything larger than 100 server-side.
 */
export function GovernanceDryRunModal({ policyPackId }: GovernanceDryRunModalProps) {
  return <PolicyPackDryRunDialog key={policyPackId} policyPackId={policyPackId} />;
}

function PolicyPackDryRunDialog({ policyPackId }: GovernanceDryRunModalProps) {
  const router = useRouter();
  const pathname = usePathname() ?? GOVERNANCE_POLICY_PACKS_PATH;
  const searchParams = useSearchParams();
  const dryRunOpenParam = searchParams.get("dryRunOpen");
  const [open, setOpenState] = useState(() => parsePolicyPackDryRunConfirmOpenFromSearch(dryRunOpenParam));
  const [thresholdsJson, setThresholdsJson] = useState<string>(
    '{"maxCriticalFindings":"0","maxHighFindings":"3"}',
  );
  const [runIdsRaw, setRunIdsRaw] = useState<string>("");
  const [pageSize, setPageSize] = useState<number>(POLICY_PACK_DRY_RUN_DEFAULT_PAGE_SIZE);
  const [busy, setBusy] = useState(false);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);
  const [result, setResult] = useState<PolicyPackDryRunResponse | null>(null);
  const activeRequestId = useRef(0);

  const reset = useCallback(() => {
    activeRequestId.current += 1;
    setBusy(false);
    setErrorMessage(null);
    setResult(null);
  }, []);

  const syncDryRunOpenToUrl = useCallback(
    (nextOpen: boolean) => {
      router.replace(
        policyPackDryRunConfirmHrefFromSearch(searchParams.toString(), nextOpen, pathname),
        { scroll: false },
      );
    },
    [pathname, router, searchParams],
  );

  useEffect(() => {
    const next = parsePolicyPackDryRunConfirmOpenFromSearch(dryRunOpenParam);
    setOpenState(next);
    if (!next) {
      reset();
    }
  }, [dryRunOpenParam, reset]);

  const onOpenChange = useCallback(
    (next: boolean) => {
      setOpenState(next);
      syncDryRunOpenToUrl(next);

      if (!next) {
        reset();
      }
    },
    [reset, syncDryRunOpenToUrl],
  );

  useEffect(() => () => {
    activeRequestId.current += 1;
  }, []);

  const onSubmit = useCallback(async () => {
    if (busy) {
      return;
    }

    const requestId = ++activeRequestId.current;
    const isCurrentRequest = () => requestId === activeRequestId.current;
    setBusy(true);
    setErrorMessage(null);
    setResult(null);

    let parsedThresholds: Record<string, string>;

    try {
      const parsed: unknown = JSON.parse(thresholdsJson);

      if (parsed === null || typeof parsed !== "object" || Array.isArray(parsed)) {
        throw new Error("Proposed thresholds must be a JSON object of key/value strings.");
      }

      parsedThresholds = Object.fromEntries(
        Object.entries(parsed as Record<string, unknown>).map(([k, v]) => [k, String(v)]),
      );
    } catch (e) {
      const message = e instanceof Error ? e.message : "Invalid JSON.";
      setErrorMessage(`Could not parse proposed thresholds JSON: ${message}`);
      setBusy(false);

      return;
    }

    const runIds = runIdsRaw
      .split(/[\s,]+/g)
      .map((s) => s.trim())
      .filter((s) => s.length > 0);

    if (runIds.length === 0) {
      setErrorMessage("Provide at least one review id to evaluate.");
      setBusy(false);

      return;
    }

    try {
      const response = await dryRunPolicyPack(
        policyPackId,
        { proposedThresholds: parsedThresholds, evaluateAgainstRunIds: runIds },
        { pageSize, page: 1 },
      );
      if (isCurrentRequest()) {
        setResult(response);
      }
    } catch (e) {
      if (!isCurrentRequest()) {
        return;
      }

      const failure = toApiLoadFailure(e);
      const blocked = policyPackDryRunMutationBlockedReason(failure);

      setErrorMessage(blocked ?? failure.message);
    } finally {
      if (isCurrentRequest()) {
        setBusy(false);
      }
    }
  }, [busy, pageSize, policyPackId, runIdsRaw, thresholdsJson]);

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogTrigger asChild>
        <Button type="button" variant="default" data-testid="open-dry-run-modal">
          Open dry-run / what-if
        </Button>
      </DialogTrigger>
      <DialogContent className="sm:max-w-2xl">
        <DialogHeader>
          <DialogTitle>Policy dry-run</DialogTitle>
          <DialogDescription>
            Simulate proposed threshold changes for this policy pack against historic reviews without
            persisting changes. This preview uses a sample page (default{" "}
            {POLICY_PACK_DRY_RUN_DEFAULT_PAGE_SIZE}, server cap {POLICY_PACK_DRY_RUN_MAX_PAGE_SIZE}) — not a
            complete career inventory.
          </DialogDescription>
        </DialogHeader>

        <div className="grid gap-4">
          <div className="grid gap-2">
            <Label htmlFor="dry-run-thresholds-json">Proposed thresholds (JSON object)</Label>
            <textarea
              id="dry-run-thresholds-json"
              data-testid="dry-run-thresholds-json"
              className={cn("min-h-[120px] rounded-md border border-neutral-300 bg-white p-2 font-mono dark:border-neutral-700 dark:bg-neutral-900", OPERATOR_TYPOGRAPHY.helper)}
              value={thresholdsJson}
              onChange={(e) => setThresholdsJson(e.target.value)}
              spellCheck={false}
            />
            <p className={cn("text-neutral-500 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.helper)}>
              Values are sent through the LLM-prompt redaction pipeline before being persisted in
              the audit log (PENDING_QUESTIONS Q37).
            </p>
          </div>

          <div className="grid gap-2">
            <Label htmlFor="dry-run-run-ids">Review ids (comma or whitespace separated)</Label>
            <Input
              id="dry-run-run-ids"
              data-testid="dry-run-run-ids"
              value={runIdsRaw}
              onChange={(e) => setRunIdsRaw(e.target.value)}
              autoComplete="off"
              placeholder="run-001, run-002"
            />
          </div>

          <div className="grid gap-2">
            <Label htmlFor="dry-run-page-size">
              Page size (default {POLICY_PACK_DRY_RUN_DEFAULT_PAGE_SIZE}, max{" "}
              {POLICY_PACK_DRY_RUN_MAX_PAGE_SIZE})
            </Label>
            <Input
              id="dry-run-page-size"
              data-testid="dry-run-page-size"
              type="number"
              min={1}
              max={POLICY_PACK_DRY_RUN_MAX_PAGE_SIZE}
              value={pageSize}
              onChange={(e) => {
                const next = Number(e.target.value);
                setPageSize(Number.isFinite(next) && next > 0 ? next : POLICY_PACK_DRY_RUN_DEFAULT_PAGE_SIZE);
              }}
            />
          </div>

          {errorMessage !== null ? (
            <div
              role="alert"
              data-testid="dry-run-error"
              className={cn("rounded-md border border-rose-600/40 bg-al-surface-raised px-3 py-2 text-al-text-primary dark:border-rose-700/50", OPERATOR_TYPOGRAPHY.body)}
            >
              {errorMessage}
            </div>
          ) : null}

          {result !== null ? (
            <section
              data-testid="dry-run-result"
              className={cn("grid gap-2 rounded-md border border-neutral-200 p-3 dark:border-neutral-700", OPERATOR_TYPOGRAPHY.body)}
            >
              {(() => {
                const simulationSummary: PolicyPackSimulationSummary | null =
                  buildPolicyPackSimulationSummary(result);

                return simulationSummary !== null ? (
                  <div
                    className="rounded-md border border-neutral-200 bg-neutral-50 px-3 py-2 dark:border-neutral-700 dark:bg-neutral-900/40"
                    data-testid="policy-pack-simulation-summary"
                  >
                    <p className="m-0 font-semibold">{simulationSummary.headline}</p>
                    <p className={cn("m-0 mt-1 text-neutral-600 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.helper)}>
                      {simulationSummary.detail}
                    </p>
                  </div>
                ) : null;
              })()}
              <div className="font-semibold">Result</div>
              <div>
                Evaluated {result.deltaCounts.evaluated} review(s) — would block{" "}
                <strong>{result.deltaCounts.wouldBlock}</strong> · would allow{" "}
                <strong>{result.deltaCounts.wouldAllow}</strong> · missing{" "}
                <strong>{result.deltaCounts.runMissing}</strong>
              </div>
              <div>
                Page {result.page} · page size{" "}
                <span data-testid="dry-run-result-page-size">{result.pageSize}</span>
                {formatInventoryShowingLine(result.returnedRuns, result.totalRequestedRuns) !== null ? (
                  <>
                    {" · "}
                    <span data-testid="dry-run-result-showing-count">
                      {formatInventoryShowingLine(result.returnedRuns, result.totalRequestedRuns)}
                    </span>
                  </>
                ) : (
                  <> · returned {result.returnedRuns} of {result.totalRequestedRuns}</>
                )}
              </div>
              <div className="grid gap-1">
                <div className={cn("text-neutral-500 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.helper)}>
                  Proposed thresholds (after redaction):
                </div>
                <pre
                  data-testid="dry-run-redacted-json"
                  className={cn("whitespace-pre-wrap break-words rounded-md bg-neutral-100 p-2 font-mono dark:bg-neutral-800", OPERATOR_TYPOGRAPHY.helper)}
                >
                  {result.proposedThresholdsRedactedJson}
                </pre>
              </div>
            </section>
          ) : null}
        </div>

        <DialogFooter>
          <Button type="button" variant="outline" onClick={() => onOpenChange(false)}>
            Close
          </Button>
          <Button
            type="button"
            data-testid="dry-run-submit"
            onClick={() => void onSubmit()}
            disabled={busy}
          >
            {busy ? "Evaluating…" : "Evaluate"}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
