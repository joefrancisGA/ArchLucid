"use client";

import { useCallback, useMemo, useState } from "react";

import { Button } from "@/components/ui/button";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import {
  ARCHITECTURE_DIAGRAM_VISION_ACCEPT_SELECTED,
  ARCHITECTURE_DIAGRAM_VISION_INTERPRET_ACTION,
} from "@/lib/architecture/architecture-diagram-copy";
import {
  postArchitectureDiagramVisionIngest,
  VISION_DIAGRAM_HONESTY_LABEL,
} from "@/lib/architecture/architecture-diagram-vision-ingest-api";
import { filterVisionDiagramIngestModel } from "@/lib/architecture/filter-vision-diagram-ingest-selection";
import { ingestArchitectureDiagram } from "@/lib/infra-evidence/infra-evidence-diagram-reconcile-api";
import { formatInfraEvidenceSealedManifestAwareApiError } from "@/lib/infra-evidence/infra-evidence-sealed-manifest-conflict";
import { STRUCTURED_DIAGRAM_CONTEXT_CONTENT_TYPE } from "@/lib/architecture-spine/supported-context-document-content-types";
import type { PixelDiagramNotVerifiableSource } from "@/lib/architecture-spine/read-pixel-diagram-not-verifiable-sources";
import { isStaticDemoPayloadFallbackEnabled } from "@/lib/operator-static-demo/eligibility";
import { shouldSkipLiveAuthorityRunScopedApi } from "@/lib/operator-static-demo/run-scoped-live-api";
import { buildRunStoredEvidenceFilePath } from "@/lib/runs/run-stored-evidence-file-api";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { cn } from "@/lib/utils";
import type { components } from "@/lib/api-types/schemas.generated";

type VisionDiagramIngestResult = components["schemas"]["VisionDiagramIngestResult"];

export type ArchitectureDiagramVisionInterpretDialogProps = {
  readonly open: boolean;
  readonly runId: string;
  readonly pixelSource: PixelDiagramNotVerifiableSource;
  readonly onOpenChange: (open: boolean) => void;
  readonly onAccepted?: () => void;
};

async function blobToBase64(blob: Blob): Promise<string> {
  return await new Promise<string>((resolve, reject) => {
    const reader = new FileReader();

    reader.onerror = () => reject(reader.error ?? new Error("Failed to read blob as base64"));
    reader.onload = () => {
      const result = reader.result;

      if (typeof result !== "string") {
        reject(new Error("Unexpected FileReader result type"));
        return;
      }

      // result is a DataURL: "data:<mime>;base64,<payload>"
      const commaIndex = result.indexOf(",");
      if (commaIndex < 0) {
        reject(new Error("Unexpected DataURL format"));
        return;
      }

      resolve(result.slice(commaIndex + 1));
    };

    reader.readAsDataURL(blob);
  });
}

export function ArchitectureDiagramVisionInterpretDialog(
  props: ArchitectureDiagramVisionInterpretDialogProps,
): React.JSX.Element {
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [visionResult, setVisionResult] = useState<VisionDiagramIngestResult | null>(null);
  const [selectedNodeIds, setSelectedNodeIds] = useState<ReadonlySet<string>>(() => new Set());

  const evidenceItemId = props.pixelSource.evidenceItemId?.trim() ?? "";
  const fileLabel = props.pixelSource.fileName?.trim() ?? "diagram.png";
  const previewPath =
    evidenceItemId.length > 0
      ? `/api/proxy${buildRunStoredEvidenceFilePath(props.runId, evidenceItemId, "inline")}`
      : null;

  const proposedNodes = visionResult?.model?.nodes?.filter((node) => node.removed !== true) ?? [];
  const proposedEdges = visionResult?.model?.edges?.filter((edge) => edge.removed !== true) ?? [];
  const honestyLabel = visionResult?.interpretationHonestyLabel ?? VISION_DIAGRAM_HONESTY_LABEL;
  const canAccept = selectedNodeIds.size > 0 && !busy;

  const resetState = useCallback(() => {
    setBusy(false);
    setError(null);
    setVisionResult(null);
    setSelectedNodeIds(new Set());
  }, []);

  const runInterpret = useCallback(async () => {
    if (evidenceItemId.length === 0) {
      setError("Stored evidence id was not recorded for this diagram file.");
      return;
    }

    setBusy(true);
    setError(null);

    try {
      const response = await fetch(previewPath ?? "");
      const blob = await response.blob();
      const contentBase64 = await blobToBase64(blob);
      const format = props.pixelSource.sourceMimeType.includes("jpeg") ? "jpeg" : "png";
      const useSimulator =
        isStaticDemoPayloadFallbackEnabled() || shouldSkipLiveAuthorityRunScopedApi(props.runId);
      const result = await postArchitectureDiagramVisionIngest(props.runId, {
        contentBase64,
        format,
        name: fileLabel,
        useSimulator,
      });

      setVisionResult(result);
      setSelectedNodeIds(new Set());
    } catch (interpretError: unknown) {
      setError(formatInfraEvidenceSealedManifestAwareApiError(interpretError));
    } finally {
      setBusy(false);
    }
  }, [evidenceItemId, fileLabel, previewPath, props.pixelSource.sourceMimeType, props.runId]);

  const acceptSelected = useCallback(async () => {
    if (visionResult?.model === undefined || visionResult.model === null) {
      return;
    }

    setBusy(true);
    setError(null);

    try {
      const filtered = filterVisionDiagramIngestModel(visionResult.model, selectedNodeIds);

      await ingestArchitectureDiagram(props.runId, {
        sources: [
          {
            name: fileLabel,
            format: STRUCTURED_DIAGRAM_CONTEXT_CONTENT_TYPE,
            content: JSON.stringify(filtered),
          },
        ],
      });

      props.onAccepted?.();
      props.onOpenChange(false);
      resetState();
    } catch (acceptError: unknown) {
      setError(formatInfraEvidenceSealedManifestAwareApiError(acceptError));
    } finally {
      setBusy(false);
    }
  }, [fileLabel, props, resetState, selectedNodeIds, visionResult?.model]);

  const toggleNode = useCallback((nodeId: string) => {
    setSelectedNodeIds((current) => {
      const next = new Set(current);

      if (next.has(nodeId)) {
        next.delete(nodeId);
      } else {
        next.add(nodeId);
      }

      return next;
    });
  }, []);

  const dialogTitle = useMemo(() => `${ARCHITECTURE_DIAGRAM_VISION_INTERPRET_ACTION}: ${fileLabel}`, [fileLabel]);

  return (
    <Dialog
      open={props.open}
      onOpenChange={(open) => {
        if (!open) {
          resetState();
        }

        props.onOpenChange(open);
      }}
    >
      <DialogContent className="max-w-4xl" data-testid="architecture-diagram-vision-interpret-dialog">
        <DialogHeader>
          <DialogTitle>{dialogTitle}</DialogTitle>
          <DialogDescription>{VISION_DIAGRAM_HONESTY_LABEL}</DialogDescription>
        </DialogHeader>
        <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)} role="status" data-testid="architecture-diagram-vision-honesty-label">
          {honestyLabel}
        </p>
        <div className="grid gap-4 md:grid-cols-2">
          <div className="min-h-[12rem] rounded-md border border-neutral-200 p-2 dark:border-neutral-800">
            {previewPath !== null ? (
              // eslint-disable-next-line @next/next/no-img-element -- ESI stored-file preview URL is authoritative for pixel diagrams.
              <img
                src={previewPath}
                alt={`Stored diagram preview for ${fileLabel}`}
                className="max-h-64 w-full object-contain"
                data-testid="architecture-diagram-vision-preview-image"
              />
            ) : (
              <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)}>Preview requires a stored evidence file id.</p>
            )}
          </div>
          <div className="space-y-2">
            {visionResult === null ? (
              <Button
                type="button"
                variant="outline"
                disabled={busy || previewPath === null}
                data-testid="architecture-diagram-vision-run-interpret"
                onClick={() => void runInterpret()}
              >
                {ARCHITECTURE_DIAGRAM_VISION_INTERPRET_ACTION}
              </Button>
            ) : (
              <>
                <p className={cn("m-0 font-medium", OPERATOR_TYPOGRAPHY.body)}>Proposed shapes</p>
                <ul className="m-0 max-h-48 list-none space-y-1 overflow-auto p-0" data-testid="architecture-diagram-vision-proposed-list">
                  {proposedNodes.map((node) => {
                    const nodeId = node.id?.trim() ?? "";

                    if (nodeId.length === 0) {
                      return null;
                    }

                    return (
                      <li key={nodeId}>
                        <label className={cn("flex items-center gap-2", OPERATOR_TYPOGRAPHY.helper)}>
                          <input
                            type="checkbox"
                            checked={selectedNodeIds.has(nodeId)}
                            onChange={() => toggleNode(nodeId)}
                            data-testid={`architecture-diagram-vision-select-${nodeId}`}
                          />
                          {node.label ?? nodeId}
                        </label>
                      </li>
                    );
                  })}
                </ul>
                {proposedEdges.length > 0 ? (
                  <ul className={cn("m-0 list-disc pl-5", OPERATOR_TYPOGRAPHY.helper)}>
                    {proposedEdges.map((edge) => (
                      <li key={edge.id ?? `${edge.sourceId}-${edge.targetId}`}>
                        {edge.sourceId} → {edge.targetId}
                        {edge.label ? ` (${edge.label})` : ""}
                      </li>
                    ))}
                  </ul>
                ) : null}
                <Button
                  type="button"
                  variant="default"
                  disabled={!canAccept}
                  data-testid="architecture-diagram-vision-accept-selected"
                  onClick={() => void acceptSelected()}
                >
                  {ARCHITECTURE_DIAGRAM_VISION_ACCEPT_SELECTED}
                </Button>
              </>
            )}
          </div>
        </div>
        {error !== null ? (
          <p className={cn("m-0 text-rose-700 dark:text-rose-300", OPERATOR_TYPOGRAPHY.helper)} role="alert">
            {error}
          </p>
        ) : null}
      </DialogContent>
    </Dialog>
  );
}