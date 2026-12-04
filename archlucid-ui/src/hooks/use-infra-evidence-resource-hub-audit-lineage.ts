"use client";

import { useEffect, useState } from "react";

import {
  fetchCachedInfraEvidenceResourceHub,
} from "@/lib/infra-evidence/infra-evidence-resource-hub-cache";
import { formatInfraEvidenceHubApiError } from "@/lib/infra-evidence/infra-evidence-hub-api";
import type { CloudResourceEvidenceHubResponse } from "@/lib/infra-evidence/infra-evidence-hub-types";

type SettledHub = {
  readonly cloudResourceId: string;
  readonly snapshotId: string | undefined;
  readonly hub: CloudResourceEvidenceHubResponse | null;
  readonly loadError: string | null;
};

export function useInfraEvidenceResourceHubAuditLineage(
  cloudResourceId: string,
  snapshotId?: string,
): {
  readonly hub: CloudResourceEvidenceHubResponse | null;
  readonly loading: boolean;
  readonly loadError: string | null;
} {
  const [settled, setSettled] = useState<SettledHub | null>(null);
  const normalizedSnapshotId = snapshotId?.trim() || undefined;
  const hasSelection = cloudResourceId.trim().length > 0;

  useEffect(() => {
    if (!hasSelection) {
      return;
    }

    let cancelled = false;

    async function loadHub() {
      try {
        const hub = await fetchCachedInfraEvidenceResourceHub(cloudResourceId, {
          snapshotId: normalizedSnapshotId,
        });

        if (!cancelled) {
          setSettled({ cloudResourceId, snapshotId: normalizedSnapshotId, hub, loadError: null });
        }
      } catch (error: unknown) {
        if (!cancelled) {
          setSettled({
            cloudResourceId,
            snapshotId: normalizedSnapshotId,
            hub: null,
            loadError: formatInfraEvidenceHubApiError(error),
          });
        }
      }
    }

    void loadHub();

    return () => {
      cancelled = true;
    };
  }, [cloudResourceId, hasSelection, normalizedSnapshotId]);

  // Workbenches can render audit lineage while loading. Never attach the previous selection's evidence.
  const current = hasSelection
    && settled?.cloudResourceId === cloudResourceId
    && settled.snapshotId === normalizedSnapshotId
    ? settled
    : null;

  return {
    hub: current?.hub ?? null,
    loading: hasSelection && current === null,
    loadError: current?.loadError ?? null,
  };
}
