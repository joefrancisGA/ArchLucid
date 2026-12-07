"use client";

import { cn } from "@/lib/utils";
import { useCallback, useLayoutEffect, useMemo, useRef, useState, type ReactElement, type RefObject } from "react";

import { Button } from "@/components/ui/button";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import { RunStoredEvidenceDiagramPreviewBody } from "@/components/runs/RunStoredEvidenceDiagramPreviewBody";
import { showError } from "@/lib/toast";
import { downloadRunStoredEvidenceFile, fetchRunStoredEvidenceFileBlob } from "@/lib/runs/run-stored-evidence-file-api";
import {
  parseRunStoredEvidencePreviewShapeFromSearch,
  RUN_STORED_EVIDENCE_PREVIEW_SHAPE_PARAM,
  runStoredEvidencePreviewShapeHrefFromSearch,
} from "@/lib/runs/run-stored-evidence-preview-shape-url";
import { StoredEvidenceFileContentSafety } from "@/lib/runs/run-stored-evidence-preview-policy";
import { usePathname, useSearchParams } from "next/navigation";
import { commitHrefIfChanged, readWindowLocationSearch } from "@/lib/navigation/replace-if-href-changed";
import { RUN_DETAIL_CAPTURED_EVIDENCE_CONTENT_TYPE_NOT_ON_ROW_YET_COPY } from "@/lib/runs/run-detail-create-home-captured-evidence";

export type RunStoredEvidencePreviewState = {
  readonly evidenceItemId: string;
  readonly fileName: string;
  readonly contentType: string;
  readonly previewKind: "image" | "text" | "pdf";
  readonly objectUrl: string;
  readonly textContent?: string;
  readonly highlightShapeId?: string | null;
};

export type RunStoredEvidencePreviewDialogProps = {
  readonly runId: string;
  readonly preview: RunStoredEvidencePreviewState | null;
  readonly onClose: () => void;
};

export async function openRunStoredEvidencePreview(
  runId: string,
  evidenceItemId: string,
  fileName: string,
  contentType: string,
  highlightShapeId: string | null = null,
): Promise<RunStoredEvidencePreviewState | "download-only" | null> {
  const previewKind = StoredEvidenceFileContentSafety.resolvePreviewKind(contentType, fileName);

  if (previewKind === "download-only") {
    return "download-only";
  }

  try {
    const { blob } = await fetchRunStoredEvidenceFileBlob(runId, evidenceItemId, "inline");
    if (previewKind === "text") {
      const textContent = await blob.text();

      return {
        evidenceItemId,
        fileName,
        contentType,
        previewKind,
        objectUrl: URL.createObjectURL(blob),
        textContent,
        highlightShapeId,
      };
    }

    return {
      evidenceItemId,
      fileName,
      contentType,
      previewKind,
      objectUrl: URL.createObjectURL(blob),
      highlightShapeId,
    };
  } catch {
    return null;
  }
}

export function RunStoredEvidencePreviewDialog(props: RunStoredEvidencePreviewDialogProps): ReactElement {
  const handleDownload = useCallback(async () => {
    if (props.preview === null) {
      return;
    }

    try {
      await downloadRunStoredEvidenceFile(props.runId, props.preview.evidenceItemId, props.preview.fileName);
    } catch {
      showError("Download", "Could not download this submitted evidence file.");
    }
  }, [props.preview, props.runId]);

  return (
    <Dialog
      open={props.preview !== null}
      onOpenChange={(open) => {
        if (!open) {
          props.onClose();
        }
      }}
    >
      <DialogContent
        className="max-h-[90vh] max-w-4xl overflow-hidden"
        data-testid="run-stored-evidence-preview-dialog"
      >
        {props.preview !== null ? (
          <>
            <DialogHeader>
              <DialogTitle>{props.preview.fileName}</DialogTitle>
              <DialogDescription>
                Submitted evidence preview. Use Download to save a copy — this is not the sealed review record.
              </DialogDescription>
            </DialogHeader>
            <div className="mt-3 max-h-[65vh] overflow-auto">
              {props.preview.previewKind === "image" ? (
                <img
                  src={props.preview.objectUrl}
                  alt={props.preview.fileName}
                  className="mx-auto max-h-[60vh] max-w-full object-contain"
                />
              ) : null}
              {props.preview.previewKind === "pdf" ? (
                <iframe
                  title={props.preview.fileName}
                  src={props.preview.objectUrl}
                  className="h-[60vh] w-full border border-neutral-200"
                />
              ) : null}
              {props.preview.previewKind === "text" ? (
                <RunStoredEvidenceDiagramPreviewBody
                  fileName={props.preview.fileName}
                  contentType={props.preview.contentType}
                  textContent={props.preview.textContent ?? ""}
                  highlightShapeId={props.preview.highlightShapeId ?? null}
                />
              ) : null}
            </div>
            <div className="mt-4 flex justify-end">
              <Button type="button" variant="outline" onClick={() => void handleDownload()}>
                Download
              </Button>
            </div>
          </>
        ) : null}
      </DialogContent>
    </Dialog>
  );
}

export type StoredEvidenceFileActionHandlers = {
  readonly onOpen: (input: {
    readonly evidenceItemId: string;
    readonly fileName: string;
    readonly contentType: string;
  }) => void;
  readonly onDownload: (input: {
    readonly evidenceItemId: string;
    readonly fileName: string;
  }) => void;
};

export const STORED_EVIDENCE_CONTENT_TYPE_NOT_STORED_COPY =
  "Content type was not stored." as const;

export const STORED_EVIDENCE_CONTENT_TYPE_STORED_EMPTY_COPY =
  "Content type was stored empty." as const;

export const STORED_EVIDENCE_FILE_NAME_NOT_STORED_COPY = "File name was not stored." as const;

export const STORED_EVIDENCE_FILE_NAME_STORED_EMPTY_COPY = "File name was stored empty." as const;

function resolveStoredEvidenceFileNameDisplay(fileName: string): string {
  if (fileName === null || fileName === undefined) {
    return STORED_EVIDENCE_FILE_NAME_NOT_STORED_COPY;
  }

  if (fileName.trim().length === 0) {
    return STORED_EVIDENCE_FILE_NAME_STORED_EMPTY_COPY;
  }

  return fileName;
}

function resolveStoredEvidenceContentTypeOmission(
  contentType: string | null | undefined,
  contentTypeCatalogPending: boolean,
): { readonly showOmission: boolean; readonly storedEmpty: boolean; readonly catalogPending: boolean } {
  if (contentTypeCatalogPending) {
    return { showOmission: true, storedEmpty: false, catalogPending: true };
  }

  if (contentType === null || contentType === undefined) {
    return { showOmission: true, storedEmpty: false, catalogPending: false };
  }

  if (contentType.length === 0) {
    return { showOmission: true, storedEmpty: true, catalogPending: false };
  }

  if (contentType.trim().length === 0) {
    return { showOmission: true, storedEmpty: true, catalogPending: false };
  }

  return { showOmission: false, storedEmpty: false, catalogPending: false };
}

export type StoredEvidenceFileCellsProps = {
  readonly runId: string;
  readonly evidenceItemId: string;
  readonly fileName: string;
  readonly contentType?: string | null;
  readonly contentTypeCatalogPending?: boolean;
  readonly handlers: StoredEvidenceFileActionHandlers;
  readonly openButtonRef?: RefObject<HTMLElement | null>;
};

export function StoredEvidenceFileCells(props: StoredEvidenceFileCellsProps): ReactElement {
  const fileNameDisplay = resolveStoredEvidenceFileNameDisplay(props.fileName);
  const contentTypeOmission = resolveStoredEvidenceContentTypeOmission(
    props.contentType,
    props.contentTypeCatalogPending === true,
  );
  const showContentTypeOmission = contentTypeOmission.showOmission;
  const contentTypeForPreview =
    showContentTypeOmission ? "" : (props.contentType ?? "").trim();
  const previewKind = StoredEvidenceFileContentSafety.resolvePreviewKind(
    contentTypeForPreview,
    props.fileName,
  );
  const canPreview = !showContentTypeOmission && previewKind !== "download-only";
  const contentTypeOmissionCopy = contentTypeOmission.catalogPending
    ? RUN_DETAIL_CAPTURED_EVIDENCE_CONTENT_TYPE_NOT_ON_ROW_YET_COPY
    : contentTypeOmission.storedEmpty
      ? STORED_EVIDENCE_CONTENT_TYPE_STORED_EMPTY_COPY
      : STORED_EVIDENCE_CONTENT_TYPE_NOT_STORED_COPY;

  return (
    <div className="flex flex-wrap items-center gap-2">
      {canPreview ? (
        <button
          type="button"
          className={cn(
            "font-medium text-al-link underline-offset-2 hover:underline focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-al-focus",
          )}
          onClick={(event) => {
            if (props.openButtonRef !== undefined) {
              const openButtonRef = props.openButtonRef;
              openButtonRef.current = event.currentTarget;
            }

            props.handlers.onOpen({
              evidenceItemId: props.evidenceItemId,
              fileName: props.fileName,
              contentType: showContentTypeOmission ? contentTypeOmissionCopy : contentTypeForPreview,
            });
          }}
        >
          {fileNameDisplay}
        </button>
      ) : (
        <span className="font-medium text-al-text-primary">{fileNameDisplay}</span>
      )}
      {showContentTypeOmission ? (
        <span className="text-al-text-secondary">{contentTypeOmissionCopy}</span>
      ) : null}
      <Button
        type="button"
        variant="outline"
        size="sm"
        data-testid={`run-detail-evidence-download-${props.evidenceItemId}`}
        aria-label={`Download ${fileNameDisplay}`}
        onClick={() =>
          props.handlers.onDownload({
            evidenceItemId: props.evidenceItemId,
            fileName: props.fileName,
          })
        }
      >
        Download
      </Button>
    </div>
  );
}

export function useStoredEvidenceFileActions(runId: string): {
  readonly preview: RunStoredEvidencePreviewState | null;
  readonly closePreview: () => void;
  readonly handlers: StoredEvidenceFileActionHandlers;
  readonly openButtonRef: RefObject<HTMLElement | null>;
} {
  const pathname = usePathname() ?? "/";
  const searchParams = useSearchParams();
  const highlightShapeId = parseRunStoredEvidencePreviewShapeFromSearch(
    searchParams.get(RUN_STORED_EVIDENCE_PREVIEW_SHAPE_PARAM),
  );
  const scope = useMemo(() => ({ runId }), [runId]);
  const [selection, setSelection] = useState<{
    scope: typeof scope;
    preview: RunStoredEvidencePreviewState;
  } | null>(null);
  const preview = selection?.scope === scope ? selection.preview : null;
  const requestVersion = useRef(0);
  const activeObjectUrl = useRef<string | null>(null);
  const openButtonRef = useRef<HTMLElement | null>(null);
  const releasePreview = useCallback(() => {
    if (activeObjectUrl.current !== null) {
      URL.revokeObjectURL(activeObjectUrl.current);
      activeObjectUrl.current = null;
    }
  }, []);

  useLayoutEffect(() => () => {
    requestVersion.current += 1;
    releasePreview();
  }, [scope, releasePreview]);

  const closePreview = useCallback(() => {
    requestVersion.current += 1;
    releasePreview();
    setSelection(null);

    commitHrefIfChanged(
      runStoredEvidencePreviewShapeHrefFromSearch(readWindowLocationSearch(), null, pathname),
      { notify: false },
    );

    queueMicrotask(() => {
      openButtonRef.current?.focus();
    });
  }, [pathname, releasePreview]);

  const handlers: StoredEvidenceFileActionHandlers = {
    onOpen: (input) => {
      const version = ++requestVersion.current;
      void (async () => {
        const result = await openRunStoredEvidencePreview(
          runId,
          input.evidenceItemId,
          input.fileName,
          input.contentType,
          highlightShapeId,
        );

        if (version !== requestVersion.current) {
          if (result !== null && result !== "download-only") URL.revokeObjectURL(result.objectUrl);
          return;
        }

        if (result === null) {
          showError("Open evidence", "Could not open this submitted evidence file.");

          return;
        }

        if (result === "download-only") {
          try {
            await downloadRunStoredEvidenceFile(runId, input.evidenceItemId, input.fileName);
          } catch {
            showError("Download", "Could not download this submitted evidence file.");
          }

          return;
        }

        releasePreview();
        activeObjectUrl.current = result.objectUrl;
        setSelection({ scope, preview: result });
      })();
    },
    onDownload: (input) => {
      void (async () => {
        try {
          await downloadRunStoredEvidenceFile(runId, input.evidenceItemId, input.fileName);
        } catch {
          showError("Download", "Could not download this submitted evidence file.");
        }
      })();
    },
  };

  return { preview, closePreview, handlers, openButtonRef };
}
