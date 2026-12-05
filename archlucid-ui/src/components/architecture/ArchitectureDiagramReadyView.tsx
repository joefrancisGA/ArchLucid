"use client";

import { ArchitectureDiagramEditor } from "@/components/architecture/ArchitectureDiagramEditor";
import { ArchitectureDiagramInferredPanel } from "@/components/architecture/ArchitectureDiagramInferredPanel";
import { ArchitectureDiagramNaturalLanguagePatchDisclosure } from "@/components/architecture/ArchitectureDiagramNaturalLanguagePatchDisclosure";
import { ArchitectureDiagramRegenerateMergeDialog } from "@/components/architecture/ArchitectureDiagramRegenerateMergeDialog";
import { ArchitectureDiagramLegend } from "@/components/architecture/ArchitectureDiagramLegend";
import { ArchitectureDiagramProvenancePanel } from "@/components/architecture/ArchitectureDiagramProvenancePanel";
import { ArchitectureDiagramViewer } from "@/components/architecture/ArchitectureDiagramViewer";
import { Button } from "@/components/ui/button";
import {
  ARCHITECTURE_DIAGRAM_COPY_MERMAID_ACTION,
  ARCHITECTURE_DIAGRAM_DOWNLOAD_ACTION,
  ARCHITECTURE_DIAGRAM_EDIT_ACTION,
  ARCHITECTURE_DIAGRAM_INFERRED_LOCKED_FOR_HAND_EDIT,
  ARCHITECTURE_DIAGRAM_MERMAID_SOURCE_DISCLOSURE,
  ARCHITECTURE_DIAGRAM_SAVED_MERMAID_VS_GENERATED_MODEL_NOTICE,
  ARCHITECTURE_DIAGRAM_REGENERATE_ACTION,
  ARCHITECTURE_DIAGRAM_VIEW_MERMAID_ACTION,
  formatArchitectureDiagramUnlabeledComponentsNotice,
} from "@/lib/architecture/architecture-diagram-copy";
import { formatArchitectureDiagramMermaidSourceForDisclosure } from "@/lib/architecture/format-architecture-diagram-mermaid-source-display";
import {
  architectureDiagramMermaidSourceDisclosureHrefFromSearch,
  parseArchitectureDiagramMermaidSourceOpenFromSearch,
} from "@/lib/architecture/architecture-diagram-mermaid-source-disclosure-url";
import { commitHrefIfChanged, readWindowLocationSearch } from "@/lib/navigation/replace-if-href-changed";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { cn } from "@/lib/utils";
import { mergeArchitectureDiagramVersions } from "@/lib/architecture/merge-architecture-diagram-versions";
import type { ArchitectureDiagramModel } from "@/lib/architecture/architecture-diagram-types";
import type { MergeArchitectureDiagramVersionsResult } from "@/lib/architecture/merge-architecture-diagram-versions";
import {
  ArchitectureDiagramPathTraceControls,
  type ArchitectureDiagramPathTraceState,
} from "@/components/architecture/ArchitectureDiagramPathTraceControls";
import { useCallback, useEffect, useRef, useState } from "react";
import { usePathname } from "next/navigation";

import type { ArchitectureDiagramPanelState } from "./use-architecture-diagram-panel";

type ArchitectureDiagramReadyViewProps = {
  readonly panel: ArchitectureDiagramPanelState;
};

export function ArchitectureDiagramReadyView(props: ArchitectureDiagramReadyViewProps): React.JSX.Element | null {
  const { panel } = props;
  const pathname = usePathname() ?? "/";
  const readMermaidSourceOpenFromUrl = (): boolean =>
    parseArchitectureDiagramMermaidSourceOpenFromSearch(
      new URLSearchParams(typeof window === "undefined" ? "" : window.location.search).get(
        "architectureDiagramMermaidSourceOpen",
      ),
    );
  const [mermaidSourceOpen, setMermaidSourceOpenState] = useState(() => readMermaidSourceOpenFromUrl());
  const mermaidSourceOpenRef = useRef(mermaidSourceOpen);
  mermaidSourceOpenRef.current = mermaidSourceOpen;
  const [mergeDialogOpen, setMergeDialogOpen] = useState(false);
  const [mergePreview, setMergePreview] = useState<MergeArchitectureDiagramVersionsResult | null>(null);
  const incomingModelRef = useRef<ArchitectureDiagramModel | null>(null);
  const [architecturePathTrace, setArchitecturePathTrace] = useState<ArchitectureDiagramPathTraceState>(null);

  const handleRegenerateClick = useCallback(() => {
    void (async () => {
      if (
        panel.diagramVersionSource === "user-edit"
        && panel.diagramModel !== null
        && panel.canEdit
      ) {
        const incoming = await panel.previewIncomingGeneration();

        if (incoming?.model === null || incoming?.model === undefined || incoming.mermaidSource === null) {
          void panel.runGeneration(true);
          return;
        }

        incomingModelRef.current = incoming.model;
        setMergePreview(mergeArchitectureDiagramVersions({ user: panel.diagramModel, incoming: incoming.model }));
        setMergeDialogOpen(true);
        return;
      }

      void panel.runGeneration(true);
    })();
  }, [panel]);

  const syncMermaidSourceOpenToUrl = useCallback(
    (open: boolean) => {
      commitHrefIfChanged(
        architectureDiagramMermaidSourceDisclosureHrefFromSearch(readWindowLocationSearch(), open, pathname),
        { notify: false },
      );
    },
    [pathname],
  );

  const setMermaidSourceOpen = useCallback(
    (open: boolean) => {
      if (mermaidSourceOpenRef.current === open) {
        return;
      }

      mermaidSourceOpenRef.current = open;
      setMermaidSourceOpenState(open);
      syncMermaidSourceOpenToUrl(open);
    },
    [syncMermaidSourceOpenToUrl],
  );

  useEffect(() => {
    const syncMermaidSourceOpenFromUrl = (): void => {
      const next = readMermaidSourceOpenFromUrl();

      if (mermaidSourceOpenRef.current === next) {
        return;
      }

      mermaidSourceOpenRef.current = next;
      setMermaidSourceOpenState(next);
    };

    syncMermaidSourceOpenFromUrl();
    window.addEventListener("popstate", syncMermaidSourceOpenFromUrl);

    return () => {
      window.removeEventListener("popstate", syncMermaidSourceOpenFromUrl);
    };
  }, []);

  if (panel.displayMermaidSource === null) {
    return null;
  }

  return (
    <>
      <div className="grid gap-4 lg:grid-cols-[minmax(0,1fr)_minmax(0,18rem)]">
        <div className="min-w-0 space-y-2">
          {panel.diagramModel === null ? (
            <p
              className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
              data-testid="architecture-diagram-structured-model-not-stored"
            >
              Structured diagram metadata was not stored — the Mermaid view below is the only persisted diagram artifact.
            </p>
          ) : null}
          {panel.diagramModel !== null && panel.diagramModel.skippedUnlabeledEntityCount > 0 ? (
            <p
              className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
              data-testid="architecture-diagram-skipped-unlabeled-entities"
            >
              {formatArchitectureDiagramUnlabeledComponentsNotice(panel.diagramModel.skippedUnlabeledEntityCount)}
            </p>
          ) : null}
          {panel.diagramModel?.entitySectionHonestyLines?.map((line) => (
            <p
              key={line}
              className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
              data-testid="architecture-diagram-section-honesty"
            >
              {line}
            </p>
          )) ?? null}
          {panel.diagramModel?.diagramHonestyNotes?.map((note) => (
            <p
              key={note}
              className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
              data-testid="architecture-diagram-honesty-note"
            >
              {note}
            </p>
          )) ?? null}
          {panel.diagramWalkthrough != null ? (
            <p
              className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
              role="status"
              aria-live="polite"
              data-testid="architecture-diagram-walkthrough"
            >
              {panel.diagramWalkthrough}
            </p>
          ) : null}
          {panel.diagramModel != null ? (
            <ArchitectureDiagramPathTraceControls
              model={panel.diagramModel}
              onTraceChange={setArchitecturePathTrace}
            />
          ) : null}
          <ArchitectureDiagramViewer
            mermaidSource={panel.displayMermaidSource}
            textAlternative={panel.textAlternative}
            unmatchedDataFlows={panel.diagramModel?.unmatchedDataFlows ?? []}
            focusNodeIds={panel.diagramCameraFocusNodeIds}
            focusNonce={panel.diagramCameraFocusNonce}
            visiblePathNodeIds={
              architecturePathTrace == null ? null : [...architecturePathTrace.path.nodeIds]
            }
            visibleConnectors={
              architecturePathTrace == null ? null : [...architecturePathTrace.connectors]
            }
            onRetry={() => void panel.runGeneration(false)}
          />
        </div>
        {panel.diagramModel !== null ? (
          <div className="space-y-3">
            <ArchitectureDiagramProvenancePanel
              runId={panel.runId}
              model={panel.diagramModel}
              diagramVersionSource={panel.diagramVersionSource}
              selectedKind={panel.selectedElementKind}
              selectedId={panel.selectedElementId}
              onSelect={panel.selectDiagramElementWithUrl}
            />
            {panel.inferredReviewLocked ? (
              <p
                className={cn("m-0 text-neutral-600 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.helper)}
                role="status"
                data-testid="architecture-diagram-inferred-locked"
              >
                {ARCHITECTURE_DIAGRAM_INFERRED_LOCKED_FOR_HAND_EDIT}
              </p>
            ) : null}
            <ArchitectureDiagramInferredPanel
              model={panel.diagramModel}
              canEdit={panel.canEdit && !panel.inferredReviewLocked}
              onNodeOverride={panel.handleNodeOverride}
            />
            <ArchitectureDiagramNaturalLanguagePatchDisclosure
              model={panel.diagramModel}
              canEdit={panel.canEdit && !panel.inferredReviewLocked}
              onAcceptPatches={panel.applyAcceptedPatches}
            />
          </div>
        ) : null}
      </div>
      <ArchitectureDiagramLegend model={panel.diagramModel} />
      <div className="flex flex-wrap gap-2">
        {panel.canEdit ? (
          <Button type="button" variant="outline" size="sm" onClick={() => panel.setEditorOpen(true)}>
            {ARCHITECTURE_DIAGRAM_EDIT_ACTION}
          </Button>
        ) : null}
        <Button
          type="button"
          variant="outline"
          size="sm"
          onClick={() => handleRegenerateClick()}
          data-testid="architecture-diagram-regenerate"
        >
          {ARCHITECTURE_DIAGRAM_REGENERATE_ACTION}
        </Button>
        <details
          data-testid="architecture-diagram-mermaid-source"
          open={mermaidSourceOpen}
          onToggle={(event) => {
            event.preventDefault();
            setMermaidSourceOpen(!mermaidSourceOpenRef.current);
          }}
        >
          <summary className={cn("cursor-pointer px-1 py-2 font-medium text-neutral-700 dark:text-neutral-200", OPERATOR_TYPOGRAPHY.helper)}>
            {ARCHITECTURE_DIAGRAM_VIEW_MERMAID_ACTION}
          </summary>
          <div className="mt-2 space-y-2">
            <p className={cn("m-0 text-neutral-600 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.helper)}>
              {ARCHITECTURE_DIAGRAM_MERMAID_SOURCE_DISCLOSURE}
            </p>
            {!panel.liveModelSynced && panel.diagramModel !== null ? (
              <p
                className={cn("m-0 text-neutral-600 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.helper)}
                data-testid="architecture-diagram-saved-mermaid-honesty"
              >
                {ARCHITECTURE_DIAGRAM_SAVED_MERMAID_VS_GENERATED_MODEL_NOTICE}
              </p>
            ) : null}
            <pre className="max-h-48 overflow-auto rounded-md bg-neutral-50 p-3 text-xs dark:bg-neutral-900">
              {formatArchitectureDiagramMermaidSourceForDisclosure(panel.mermaidSource)}
            </pre>
            <div className="flex flex-wrap gap-2">
              <Button type="button" variant="outline" size="sm" onClick={() => void panel.copyMermaid()}>
                {panel.copied ? "Copied" : ARCHITECTURE_DIAGRAM_COPY_MERMAID_ACTION}
              </Button>
              <Button type="button" variant="outline" size="sm" onClick={panel.downloadMermaid}>
                {ARCHITECTURE_DIAGRAM_DOWNLOAD_ACTION}
              </Button>
            </div>
            {panel.copyError !== null ? (
              <p
                role="alert"
                className={cn("m-0 text-rose-700 dark:text-rose-300", OPERATOR_TYPOGRAPHY.helper)}
                data-testid="architecture-diagram-copy-error"
              >
                {panel.copyError}
              </p>
            ) : null}
          </div>
        </details>
      </div>

      <ArchitectureDiagramRegenerateMergeDialog
        open={mergeDialogOpen}
        mergePreview={mergePreview}
        onOpenChange={(open) => {
          setMergeDialogOpen(open);

          if (!open) {
            setMergePreview(null);
            incomingModelRef.current = null;
          }
        }}
        onApplyMerge={(takeIncomingConflictIds) => {
          const incoming = incomingModelRef.current;
          const userModel = panel.diagramModel;

          if (incoming !== null && userModel !== null) {
            panel.commitMergedRegenerate(userModel, incoming, takeIncomingConflictIds);
          }

          setMergeDialogOpen(false);
          setMergePreview(null);
          incomingModelRef.current = null;
        }}
        onDiscardEdits={() => {
          setMergeDialogOpen(false);
          setMergePreview(null);
          incomingModelRef.current = null;
          void panel.runGeneration(true);
        }}
      />

      {panel.diagramModel !== null && panel.mermaidSource !== null ? (
        <ArchitectureDiagramEditor
          open={panel.editorOpen}
          onOpenChange={panel.setEditorOpen}
          mermaidSource={panel.mermaidSource}
          versions={panel.versions}
          activeVersionId={panel.activeVersionId}
          canEdit={panel.canEdit}
          storageWriteFailed={panel.storageWriteFailed}
          pagePrimaryOwnedElsewhere={panel.pagePrimaryOwnedElsewhere}
          onSaveMermaid={panel.onSaveMermaid}
          onActivateVersion={panel.onActivateVersion}
        />
      ) : null}
    </>
  );
}
