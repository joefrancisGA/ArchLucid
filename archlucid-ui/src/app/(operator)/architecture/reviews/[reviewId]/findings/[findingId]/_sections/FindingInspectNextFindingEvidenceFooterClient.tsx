"use client";

import { useEffect, useMemo, useState } from "react";

import { getRunDetail } from "@/lib/api";
import { resolveNextFindingInReviewForRunDetail } from "@/lib/findings/resolve-next-finding-in-review";
import { coerceRunDetail } from "@/lib/operator/operator-response-guards";
import { getEffectiveBrowserProxyScopeHeaders } from "@/lib/operator/operator-scope-storage";
import { tryStaticDemoRunDetail } from "@/lib/operator/operator-static-demo";
import type { RunDetail } from "@/types/authority";

import { FindingInspectNextFindingEvidenceFooter } from "./FindingInspectNextFindingEvidenceFooter";

export type FindingInspectNextFindingEvidenceFooterClientProps = {
  readonly runId: string;
  readonly findingId: string;
};

/** Loads review findings and renders the next-finding evidence-trace footer when available. */
export function FindingInspectNextFindingEvidenceFooterClient(
  props: FindingInspectNextFindingEvidenceFooterClientProps,
): React.JSX.Element | null {
  const [loaded, setLoaded] = useState<{ runId: string; detail: RunDetail | null } | null>(null);

  useEffect(() => {
    const { runId } = props;
    let active = true;

    async function loadDetail(): Promise<void> {
      const scopeHeaders = getEffectiveBrowserProxyScopeHeaders();
      let detail: RunDetail | null = null;

      try {
        const envelope = await getRunDetail(runId, { scopeHeaders });
        const coerced = coerceRunDetail(envelope.data);
        detail = coerced.ok ? coerced.value : null;
      } catch {
        /* Live detail is optional; static demo covers showcase reviews. */
      }

      if (active) {
        setLoaded({ runId, detail: detail ?? tryStaticDemoRunDetail(runId) });
      }
    }

    void loadDetail();

    return () => {
      active = false;
    };
  }, [props.runId]);

  const nextFinding = useMemo(() => {
    if (loaded === null || loaded.runId !== props.runId || loaded.detail === null) {
      return null;
    }

    return resolveNextFindingInReviewForRunDetail(loaded.detail, props.findingId);
  }, [props.findingId, props.runId, loaded]);

  if (nextFinding === null) {
    return null;
  }

  return <FindingInspectNextFindingEvidenceFooter target={nextFinding} />;
}
