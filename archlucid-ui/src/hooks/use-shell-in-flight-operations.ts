"use client";

import { usePathname } from "next/navigation";
import { useEffect, useMemo, useRef, useSyncExternalStore } from "react";
import { toast } from "sonner";

import { getOperation } from "@/lib/api/operations-api";
import { showMutationSonnerError } from "@/lib/toast";
import { isApiRequestError } from "@/lib/api-request-error";
import {
  advisoryDraftOperationMissingMessage,
  isAdvisoryDraftOperationMissingError,
} from "@/lib/operations/advisory-draft-operation-missing";
import {
  clearInFlightOperations,
  getInFlightOperations,
  hydrateInFlightOperationsFromStorage,
  patchInFlightOperation,
  removeInFlightOperation,
  subscribeInFlightOperations,
  type TrackedInFlightOperation,
} from "@/lib/operations/in-flight-operations-store";
import { advisoryDraftDetailHref } from "@/lib/operations/advisory-draft-in-flight";
import { resolveOperationDetailHref } from "@/lib/operations/operation-location";
import { isStaleReRunFailureOperationPoll } from "@/lib/operations/is-stale-rerun-failure-operation-poll";
import { isTerminalOperationState } from "@/lib/operations/operation-state";
import { markReviewPipelineCompletionNotified } from "@/lib/review-pipeline-completion-notify-dedupe";
import { ARCHLUCID_OPERATOR_SCOPE_CHANGED_EVENT } from "@/lib/operator/operator-scope-storage";
import { resolveArchitectureReviewHref } from "@/lib/architecture/architecture-routes";

export const SHELL_IN_FLIGHT_POLL_MS = 2000;
export const SHELL_IN_FLIGHT_TERMINAL_HOLD_MS = 8000;

function pathnameMatchesOperation(pathname: string, operation: TrackedInFlightOperation): boolean {
  if (pathname === operation.href || pathname.startsWith(`${operation.href}/`)) {
    return true;
  }

  if (operation.runId !== null) {
    const pathOnly = pathname.split("?")[0] ?? "";
    const peerSegment = `/architecture/reviews/${encodeURIComponent(operation.runId)}`;

    if (pathOnly === peerSegment || pathOnly.startsWith(`${peerSegment}/`)) {
      return true;
    }

    const scopedBase = resolveArchitectureReviewHref(operation.runId, operation.architectureId);

    if (pathOnly === scopedBase || pathOnly.startsWith(`${scopedBase}/`)) {
      return true;
    }
  }

  if (operation.architectureId !== null) {
    const draftHref = advisoryDraftDetailHref(operation.architectureId);

    if (pathname === draftHref || pathname.startsWith(`${draftHref}/`)) {
      return true;
    }
  }

  return false;
}

function notifyTerminalIfElsewhere(
  pathname: string,
  operation: TrackedInFlightOperation,
): void {
  if (operation.terminalToastShown) {
    return;
  }

  if (pathnameMatchesOperation(pathname, operation)) {
    patchInFlightOperation(operation.operationId, { terminalToastShown: true });

    // Soft-refresh RSC panels (e.g. AI quality warnings) after async execute finishes on this route.
    window.dispatchEvent(
      new CustomEvent("archlucid:shell-operation-terminal", {
        detail: { operationId: operation.operationId, href: operation.href },
      }),
    );
    return;
  }

  patchInFlightOperation(operation.operationId, { terminalToastShown: true });

  if (operation.runId !== null) {
    markReviewPipelineCompletionNotified(operation.runId);
  }

  const href = operation.href;
  const description = operation.stepLabel;

  if (operation.state === "Succeeded") {
    toast.success(`${operation.title} finished`, {
      description,
      action: {
        label: "Open",
        onClick: () => {
          window.location.assign(href);
        },
      },
    });
    return;
  }

  if (operation.state === "Failed") {
    showMutationSonnerError(`${operation.title} failed`, {
      description,
      action: {
        label: "Open",
        onClick: () => {
          window.location.assign(href);
        },
      },
    });
    return;
  }

  toast.message(`${operation.title} canceled`, {
    description,
    action: {
      label: "Open",
      onClick: () => {
        window.location.assign(href);
      },
    },
  });
}

/**
 * Subscribes to the in-flight registry and polls GET /v1/operations/{id} until terminal (TB-2077).
 */
export function useShellInFlightOperations(): readonly TrackedInFlightOperation[] {
  const pathname = usePathname() ?? "/";
  const operations = useSyncExternalStore(
    subscribeInFlightOperations,
    getInFlightOperations,
    getInFlightOperations,
  );
  const pathnameRef = useRef(pathname);
  pathnameRef.current = pathname;

  // Hydration runs in an effect (not during render) so the server and first client snapshots match.
  useEffect(() => {
    hydrateInFlightOperationsFromStorage();
  }, []);

  useEffect(() => {
    function handleScopeChanged(): void {
      clearInFlightOperations();
    }

    window.addEventListener(ARCHLUCID_OPERATOR_SCOPE_CHANGED_EVENT, handleScopeChanged);

    return () => {
      window.removeEventListener(ARCHLUCID_OPERATOR_SCOPE_CHANGED_EVENT, handleScopeChanged);
    };
  }, []);

  const activeOperationIdsKey = useMemo(
    () =>
      operations
        .filter((row) => !isTerminalOperationState(row.state))
        .map((row) => row.operationId)
        .join("|"),
    [operations],
  );

  useEffect(() => {
    if (activeOperationIdsKey.length === 0) {
      return;
    }

    const activeIds = activeOperationIdsKey.split("|").filter((id) => id.length > 0);
    let cancelled = false;

    async function pollOnce(): Promise<void> {
      for (const operationId of activeIds) {
        if (cancelled) {
          return;
        }

        const row = getInFlightOperations().find((item) => item.operationId === operationId);

        if (row === undefined || isTerminalOperationState(row.state)) {
          continue;
        }

        // A Re-run reuses run:{runId}. An old poll must not change the replacement attempt,
        // even if the active ID list did not change or the response has a recent heartbeat.
        const isCurrentActiveAttempt = (): boolean => {
          const current = getInFlightOperations().find((item) => item.operationId === operationId);
          return !cancelled && current?.startedAtMs === row.startedAtMs
            && !isTerminalOperationState(current.state);
        };

        try {
          const detail = await getOperation(operationId);

          if (!isCurrentActiveAttempt()) {
            continue;
          }

          const runId = detail.resultRef?.runId ?? row.runId;
          const href = resolveOperationDetailHref(row.href, runId);

          if (isStaleReRunFailureOperationPoll(row, detail)) {
            continue;
          }

          patchInFlightOperation(operationId, {
            stepLabel: detail.stepLabel,
            state: detail.state,
            heartbeatUtc: detail.heartbeatUtc,
            runId,
            href,
          });

          if (isTerminalOperationState(detail.state)) {
            const latest =
              getInFlightOperations().find((item) => item.operationId === operationId) ?? {
                ...row,
                stepLabel: detail.stepLabel,
                state: detail.state,
                heartbeatUtc: detail.heartbeatUtc,
                runId,
                href,
              };
            notifyTerminalIfElsewhere(pathnameRef.current, latest);

            // Keep succeeded Suggest from overview rows until the architecture draft applies the result.
            if (detail.state === "Succeeded" && latest.retainUntilConsumed) {
              continue;
            }

            window.setTimeout(() => {
              const current = getInFlightOperations().find((item) => item.operationId === operationId);

              if (current?.startedAtMs === row.startedAtMs && isTerminalOperationState(current.state)) {
                removeInFlightOperation(operationId);
              }
            }, SHELL_IN_FLIGHT_TERMINAL_HOLD_MS);
          }
        } catch (error: unknown) {
          if (!isCurrentActiveAttempt()) {
            continue;
          }

          if (isAdvisoryDraftOperationMissingError(error)) {
            patchInFlightOperation(operationId, {
              stepLabel: advisoryDraftOperationMissingMessage(),
              state: "Failed",
            });
            removeInFlightOperation(operationId);
            continue;
          }

          if (isApiRequestError(error)) {
            // Keep the row; next interval retries. Avoid toast spam on transient poll failures.
            continue;
          }

          // Keep the row; next interval retries. Avoid toast spam on transient poll failures.
        }
      }
    }

    void pollOnce();
    const timer = window.setInterval(() => {
      void pollOnce();
    }, SHELL_IN_FLIGHT_POLL_MS);

    return () => {
      cancelled = true;
      window.clearInterval(timer);
    };
  }, [activeOperationIdsKey]);

  return operations;
}
