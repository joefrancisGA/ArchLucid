"use client";

import { useEffect, useState } from "react";

import { getRunDetail } from "@/lib/api/architecture-runs-read-detail-artifacts";
import { deriveGraphContradictionAlternatives } from "@/lib/findings/derive-graph-contradiction-alternatives";
import { resolveScopedContradictionChecklist } from "@/lib/findings/resolve-scoped-contradiction-checklist";
import { normalizeProjectId, projectIdFromScopeHeaders } from "@/lib/operator/operator-resource-scope";
import { isLiveAuthorityRunId, shouldSkipLiveAuthorityRunScopedApi } from "@/lib/operator-static-demo/run-scoped-live-api";
import { resolveScopeHeadersForRequest } from "@/lib/api/http-proxy";

const NO_ALTERNATIVES: readonly string[] = [];

/** Loads advisory contradiction alternatives for the authorized review bound to a mounted graph surface. */
export function useRunDetailGraphContradictionAlternatives(runId: string): readonly string[] {
  const [loaded, setLoaded] = useState<{ runId: string; alternatives: readonly string[] } | null>(null);
  const trimmedRunId = runId.trim();

  useEffect(() => {
    if (trimmedRunId.length === 0 || !isLiveAuthorityRunId(trimmedRunId) || shouldSkipLiveAuthorityRunScopedApi(trimmedRunId)) {
      setLoaded(null);

      return;
    }

    let canceled = false;

    async function load(): Promise<void> {
      try {
        const { data: summary } = await getRunDetail(trimmedRunId);
        const view = await resolveScopedContradictionChecklist(trimmedRunId, summary, undefined, {
          resolveScopeProjectId: async () => {
            const scopeHeaders = await resolveScopeHeadersForRequest();

            return normalizeProjectId(projectIdFromScopeHeaders(scopeHeaders));
          },
          resolveScopeHeaders: resolveScopeHeadersForRequest,
          fetchRunDetail: async (id, scopeHeaders) => {
            const envelope = await getRunDetail(id, { scopeHeaders });

            return envelope.data;
          },
        });
        const next = deriveGraphContradictionAlternatives(view.checklistCoverage);

        if (!canceled) {
          setLoaded({ runId: trimmedRunId, alternatives: next });
        }
      } catch {
        if (!canceled) {
          setLoaded(null);
        }
      }
    }

    void load();

    return () => {
      canceled = true;
    };
  }, [trimmedRunId]);

  return loaded?.runId === trimmedRunId ? loaded.alternatives : NO_ALTERNATIVES;
}
