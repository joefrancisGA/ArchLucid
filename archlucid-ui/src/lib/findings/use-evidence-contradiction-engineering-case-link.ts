"use client";

import { useEffect, useState } from "react";

import {
  evidenceContradictionEngineeringImpactsProxyHref,
  getEvidenceContradictionEngineeringCaseLink,
} from "@/lib/api/evidence-contradiction-engineering-case-link-api";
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
): EvidenceContradictionEngineeringCaseLinkState {
  const { callerAuthorityRank, isAuthorityLoading } = useOperatorNavAuthority();
  const [href, setHref] = useState<string | null>(null);
  const [loading, setLoading] = useState(false);

  useEffect(() => {
    const normalizedRunId = runId?.trim() ?? "";
    const normalizedFindingId = findingId?.trim() ?? "";

    if (isAuthorityLoading || normalizedRunId.length === 0 || normalizedFindingId.length === 0
      || callerAuthorityRank < AUTHORITY_RANK.AdminAuthority) {
      setHref(null);
      setLoading(false);
      return;
    }

    let cancelled = false;
    setLoading(true);

    void getEvidenceContradictionEngineeringCaseLink(normalizedRunId, normalizedFindingId).then((response) => {
      if (cancelled) {
        return;
      }

      const impactsPath = response?.engineeringImpactsPath?.trim() ?? "";

      setHref(impactsPath.length > 0 ? evidenceContradictionEngineeringImpactsProxyHref(impactsPath) : null);
      setLoading(false);
    });

    return () => {
      cancelled = true;
    };
  }, [callerAuthorityRank, findingId, isAuthorityLoading, runId]);

  return { href, loading };
}