"use client";
import { graphemePrefix } from "@/lib/unicode-text-boundaries";

import { cn } from "@/lib/utils";
import { usePathname } from "next/navigation";
import { useCallback, useEffect, useRef, useState } from "react";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";

import { useOperatorNavAuthority } from "@/components/operator/OperatorNavAuthorityProvider";
import { AUTHORITY_RANK } from "@/lib/nav-authority";
import { commitHrefIfChanged, readWindowLocationSearch } from "@/lib/navigation/replace-if-href-changed";
import {
  RUN_TOOL_INVOCATION_FORENSICS_TRACE_ID_PARAM,
  parseRunToolInvocationForensicsTraceIdFromSearch,
  runToolInvocationForensicsTraceDisclosureHrefFromSearch,
} from "@/lib/runs/run-tool-invocation-forensics-trace-disclosure-url";
import type { AgentTraceRawSnapshot } from "@/types/agent-forensics";

const RAW_PREVIEW_MAX_CHARS = 4000;

type RunToolInvocationForensicsRawCellProps = {
  readonly traceId: string | null | undefined;
  readonly snapshot: AgentTraceRawSnapshot | undefined;
};

function truncateForDisplay(value: string): { text: string; truncated: boolean } {
  const trimmed = value.trim();

  if (trimmed.length <= RAW_PREVIEW_MAX_CHARS) {
    return { text: trimmed, truncated: false };
  }

  return {
    text: `${graphemePrefix(trimmed, RAW_PREVIEW_MAX_CHARS)}…`,
    truncated: true,
  };
}

function formatRawFieldAbsence(value: string | null | undefined): string {
  if (value === null || value === undefined) {
    return "was not stored.";
  }

  if (value.length === 0 || value.trim().length === 0) {
    return "was stored empty.";
  }

  return "";
}

function RawField(props: { readonly label: string; readonly value: string | null | undefined }) {
  const storedValue = props.value;
  const absenceCopy = formatRawFieldAbsence(storedValue);

  if (absenceCopy.length > 0 || storedValue === null || storedValue === undefined) {
    return (
      <p className={cn("text-neutral-500 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.helper)}>
        <span className="font-medium text-neutral-600 dark:text-neutral-300">{props.label}</span> {absenceCopy}
      </p>
    );
  }

  const { text, truncated } = truncateForDisplay(storedValue);

  return (
    <div>
      <p className={cn("font-medium text-neutral-600 dark:text-neutral-300", OPERATOR_TYPOGRAPHY.helper)}>{props.label}</p>
      <pre className={cn("mt-1 max-h-48 overflow-auto whitespace-pre-wrap break-words rounded border border-neutral-200/80 bg-neutral-50 px-2 py-1.5 font-mono text-neutral-800 dark:border-neutral-700/80 dark:bg-neutral-900/60 dark:text-neutral-200", OPERATOR_TYPOGRAPHY.helper)}>
        {text}
      </pre>
      {truncated ? (
        <p className={cn("mt-1 text-neutral-500 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.helper)}>
          Preview truncated for UI safety; full text may be in durable blob storage when blob upload succeeded.
        </p>
      ) : null}
    </div>
  );
}

/**
 * TB-110: inline redacted prompt/response preview for execute-tier operators (API policy remains authoritative).
 */
export function RunToolInvocationForensicsRawCell(props: RunToolInvocationForensicsRawCellProps) {
  const pathname = usePathname() ?? "/";
  const [openTraceId, setOpenTraceIdState] = useState(() =>
    parseRunToolInvocationForensicsTraceIdFromSearch(null),
  );
  const openTraceIdRef = useRef(openTraceId);
  openTraceIdRef.current = openTraceId;

  const syncOpenTraceIdToUrl = useCallback(
    (traceId: string | null) => {
      commitHrefIfChanged(
        runToolInvocationForensicsTraceDisclosureHrefFromSearch(readWindowLocationSearch(), traceId, pathname),
        { notify: true },
      );
    },
    [pathname],
  );

  const setOpenTraceId = useCallback(
    (traceId: string | null) => {
      const next = traceId ?? "";

      if (openTraceIdRef.current === next) {
        return;
      }

      openTraceIdRef.current = next;
      setOpenTraceIdState(next);
      syncOpenTraceIdToUrl(traceId);
    },
    [syncOpenTraceIdToUrl],
  );

  useEffect(() => {
    const syncOpenTraceIdFromUrl = (): void => {
      const next = parseRunToolInvocationForensicsTraceIdFromSearch(
        new URLSearchParams(window.location.search).get(RUN_TOOL_INVOCATION_FORENSICS_TRACE_ID_PARAM),
      );

      if (openTraceIdRef.current === next) {
        return;
      }

      openTraceIdRef.current = next;
      setOpenTraceIdState(next);
    };

    syncOpenTraceIdFromUrl();
    window.addEventListener("popstate", syncOpenTraceIdFromUrl);

    return () => {
      window.removeEventListener("popstate", syncOpenTraceIdFromUrl);
    };
  }, []);

  const { callerAuthorityRank, isAuthorityLoading } = useOperatorNavAuthority();
  const canViewRaw = !isAuthorityLoading && callerAuthorityRank >= AUTHORITY_RANK.ExecuteAuthority;
  const traceId = (props.traceId ?? "").trim();
  const rawOpen = traceId.length > 0 && openTraceId === traceId;

  if (!canViewRaw) {
    return (
      <span
        className={cn("text-neutral-500 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.helper)}
        aria-label="Execute authority required"
      >
        Restricted
      </span>
    );
  }

  if (!props.snapshot) {
    return <span className={cn("text-neutral-500 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.helper)}>No trace row</span>;
  }

  const hasAny =
    (props.snapshot.userPrompt?.trim().length ?? 0) > 0 ||
    (props.snapshot.rawResponse?.trim().length ?? 0) > 0 ||
    (props.snapshot.systemPrompt?.trim().length ?? 0) > 0 ||
    (props.snapshot.parsedResultJson?.trim().length ?? 0) > 0;

  if (!hasAny) {
    return <span className={cn("text-neutral-500 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.helper)}>No inline text</span>;
  }

  return (
    <details
      className={OPERATOR_TYPOGRAPHY.helper}
      open={rawOpen}
    >
      <summary
        onClick={(event) => {
          event.preventDefault();
          setOpenTraceId(!rawOpen && traceId.length > 0 ? traceId : null);
        }}
        className="cursor-pointer text-al-accent hover:underline"
      >
        View raw
      </summary>
      <div className="mt-2 max-w-lg space-y-2 rounded border border-neutral-200/80 bg-al-surface-raised p-2 dark:border-neutral-700/80">
        <RawField label="User prompt (redacted)" value={props.snapshot.userPrompt} />
        <RawField label="Raw response (redacted)" value={props.snapshot.rawResponse} />
        <RawField label="System prompt (redacted)" value={props.snapshot.systemPrompt} />
        <RawField label="Parsed JSON" value={props.snapshot.parsedResultJson} />
      </div>
    </details>
  );
}
