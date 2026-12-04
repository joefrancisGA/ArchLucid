"use client";

import { useQueryClient } from "@tanstack/react-query";
import { useRouter } from "next/navigation";
import { useCallback, useEffect, useMemo, useRef, useState, type ReactElement } from "react";

import { RunDetailCaptureEvidenceSection } from "./RunDetailCaptureEvidenceSection";
import { RunDetailCreateHomeCapturedEvidenceInventory } from "@/components/runs/RunDetailCreateHomeCapturedEvidenceInventory";
import type { BulkEvidenceUploadSummary } from "@/lib/bulk-evidence-upload-outcome";
import {
  runStoredEvidenceCatalogQueryKey,
  useRunStoredEvidenceCatalogQuery,
} from "@/hooks/use-run-stored-evidence-catalog-query";
import {
  deriveCapturedEvidenceFromArtifacts,
  deriveCapturedEvidenceFromCatalog,
  mergeCapturedEvidenceUploadOutcomes,
  readPersistedCapturedEvidenceInventory,
  reconcileCapturedEvidenceInventory,
  writePersistedCapturedEvidenceInventory,
  type RunDetailCreateHomeCapturedEvidenceItem,
} from "@/lib/runs/run-detail-create-home-captured-evidence";

export type RunDetailCreateHomeEvidenceCaptureRegionProps = {
  readonly runId: string;
  readonly buyerPolished: boolean;
  readonly artifacts: readonly { readonly artifactId: string; readonly name: string; readonly createdUtc: string }[];
};

type CreateHomeCatalogEntry = {
  readonly evidenceItemId: string;
  readonly originalFileName: string;
  readonly contentType?: string;
  readonly createdUtc?: string;
};

/** Value-stable key so inline array literals do not retrigger inventory reconciliation every render. */
function runDetailCreateHomeArtifactsInventoryKey(
  artifacts: RunDetailCreateHomeEvidenceCaptureRegionProps["artifacts"],
): string {
  if (artifacts.length === 0) {
    return "";
  }

  return artifacts
    .map((artifact) => `${artifact.artifactId}\u001f${artifact.name}\u001f${artifact.createdUtc}`)
    .join("\u001e");
}

function runDetailCreateHomeCatalogInventoryKey(catalog: readonly CreateHomeCatalogEntry[]): string {
  if (catalog.length === 0) {
    return "";
  }

  return catalog
    .map(
      (entry) =>
        `${entry.evidenceItemId}\u001f${entry.originalFileName}\u001f${entry.contentType ?? ""}\u001f${entry.createdUtc ?? ""}`,
    )
    .join("\u001e");
}

export function RunDetailCreateHomeEvidenceCaptureRegion(
  props: RunDetailCreateHomeEvidenceCaptureRegionProps,
): ReactElement {
  const router = useRouter();
  const queryClient = useQueryClient();
  const { catalog, isLoading: catalogLoading } = useRunStoredEvidenceCatalogQuery(props.runId);
  const catalogAuthoritative = !catalogLoading && (catalog.length > 0 || props.artifacts.length === 0);
  const artifactsInventoryKey = runDetailCreateHomeArtifactsInventoryKey(props.artifacts);
  const catalogInventoryKey = runDetailCreateHomeCatalogInventoryKey(catalog);
  const catalogItems = useMemo(
    () =>
      deriveCapturedEvidenceFromCatalog(
        catalog.map((entry) => ({
          evidenceItemId: entry.evidenceItemId,
          originalFileName: entry.originalFileName,
          contentType: entry.contentType,
          createdUtc: entry.createdUtc,
        })),
      ),
    [catalogInventoryKey],
  );
  const initialCaptured = useMemo(() => {
    const serverItems =
      catalogAuthoritative
        ? catalogItems
        : catalogLoading
          ? deriveCapturedEvidenceFromArtifacts(props.artifacts)
          : catalogItems.length > 0
            ? catalogItems
            : deriveCapturedEvidenceFromArtifacts(props.artifacts);

    return reconcileCapturedEvidenceInventory(
      serverItems,
      readPersistedCapturedEvidenceInventory(props.runId),
      { catalogAuthoritative },
    );
  }, [catalogAuthoritative, catalogItems, catalogLoading, props.runId, artifactsInventoryKey]);
  const [capturedItems, setCapturedItems] = useState<readonly RunDetailCreateHomeCapturedEvidenceItem[]>(initialCaptured);
  const trackedRunIdRef = useRef(props.runId);

  useEffect(() => {
    const runIdChanged = trackedRunIdRef.current !== props.runId;
    trackedRunIdRef.current = props.runId;

    if (runIdChanged) {
      setCapturedItems(initialCaptured);
      writePersistedCapturedEvidenceInventory(props.runId, initialCaptured);
      return;
    }

    setCapturedItems((current) => {
      const next = reconcileCapturedEvidenceInventory(initialCaptured, current, { catalogAuthoritative });

      writePersistedCapturedEvidenceInventory(props.runId, next);

      return next;
    });
  }, [catalogAuthoritative, initialCaptured, props.runId]);

  const handleUploadSummary = useCallback(
    (summary: BulkEvidenceUploadSummary) => {
      if (summary.uploadedCount === 0 && summary.evidenceItemIds.length === 0
        && !summary.outcomes.some((outcome) => outcome.status === "unconfirmed")) {
        return;
      }

      setCapturedItems((current) => {
        const next = mergeCapturedEvidenceUploadOutcomes(
          current,
          summary.outcomes,
          null,
          summary.evidenceItemIds,
        );

        writePersistedCapturedEvidenceInventory(props.runId, next);

        return next;
      });
      void queryClient.invalidateQueries({ queryKey: runStoredEvidenceCatalogQueryKey(props.runId) });
      router.refresh();
    },
    [props.runId, queryClient, router],
  );

  return (
    <div className="space-y-4" data-testid="run-detail-create-home-evidence-capture-region">
      <RunDetailCreateHomeCapturedEvidenceInventory
        runId={props.runId}
        items={capturedItems}
        catalogAvailable={!catalogLoading || catalog.length > 0}
      />
      <RunDetailCaptureEvidenceSection
        runId={props.runId}
        buyerPolished={props.buyerPolished}
        onUploadSummary={handleUploadSummary}
      />
    </div>
  );
}
