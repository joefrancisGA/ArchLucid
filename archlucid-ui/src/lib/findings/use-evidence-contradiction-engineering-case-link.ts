"use client";

import { useEffect, useState } from "react";

import {
  evidenceContradictionEngineeringImpactsProxyHref,
  getEvidenceContradictionEngineeringCaseLink,
} from "@/lib/api/evidence-contradiction-engineering-case-link-api";
import { evidenceContradictionEngineeringImpactsShellHref } from "@/lib/findings/evidence-contradiction-engineering-impacts-shell-href";
import { useOperatorNavAuthority } from "@/components/operator/OperatorNavAuthorityProvider";
import { AUTHORITY_RANK } from "@/lib/nav-authority";

export type EvidenceContradictionEngineeringCaseLinkState = {
  readonly href: string | null;
  readonly loading: boolean;
};

/** Loads authorized engineering case impacts href when the caller has AdminAuthority and the API returns a retained pin match. */
export function useEvidenceContradictionEngineeringCaseLink(
  runId: string | undefined,
  findingId: string | undefined,
  snapshotId?: string | undefined,
): EvidenceContradictionEngineeringCaseLinkState {
  const { callerAuthorityRank, isAuthorityLoading } = useOperatorNavAuthority();
  const normalizedRunId = runId?.trim() ?? "";
  const normalizedFindingId = findingId?.trim() ?? "";
  const requestKey = !isAuthorityLoading && callerAuthorityRank >= AUTHORITY_RANK.AdminAuthority
    && normalizedRunId.length > 0 && normalizedFindingId.length > 0
    ? JSON.stringify([normalizedRunId, normalizedFindingId])
    : null;
  const [result, setResult] = useState<{ key: string; href: string | null } | null>(null);

  useEffect(() => {
    if (requestKey === null) {
      setResult(null);
      return;
    }

    let cancelled = false;

    void getEvidenceContradictionEngineeringCaseLink(normalizedRunId, normalizedFindingId).then((response) => {
      if (cancelled) {
        return;
      }

      const impactsPath = response?.engineeringImpactsPath?.trim() ?? "";
      const shellHref = impactsPath.length > 0 && normalizedRunId.length > 0
        ? evidenceContradictionEngineeringImpactsShellHref(impactsPath, {
            runId: normalizedRunId,
            snapshotId: snapshotId?.trim() ?? "",
            findingId: normalizedFindingId,
          })
        : null;

      setResult({
        key: requestKey,
        href: shellHref
          ?? (impactsPath.length > 0 ? evidenceContradictionEngineeringImpactsProxyHref(impactsPath) : null),
      });
    });

    return () => {
      cancelled = true;
    };
  }, [normalizedFindingId, normalizedRunId, requestKey, snapshotId]);

  // A prior result must not paint for another request or after authority is lost.
  const current = requestKey !== null && result?.key === requestKey ? result : null;
  return { href: current?.href ?? null, loading: requestKey !== null && current === null };
}
