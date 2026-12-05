"use client";

import { resolveDiagramCameraFocusNodeIdsFromArchitectureModel } from "@/lib/architecture/architecture-diagram-camera-focus";
import { useCallback, useEffect, useMemo, useRef, useState } from "react";
import { usePathname, useSearchParams } from "next/navigation";

import { applyArchitectureDiagramPatches } from "@/lib/architecture/apply-architecture-diagram-patches";
import { finalizeArchitectureDiagramPatchesForAccept } from "@/lib/architecture/finalize-architecture-diagram-patches-for-accept";
import type { ArchitectureDiagramPatch } from "@/lib/architecture/architecture-diagram-patch-types";
import { generateArchitectureDiagramAsync } from "@/lib/architecture/architecture-diagram-generate";
import { architectureDiagramModelToMermaid, isValidMermaidArchitectureDiagram } from "@/lib/architecture/architecture-diagram-mermaid";
import {
  applyIncomingLabelResolutionsToMergedModel,
  mergeArchitectureDiagramVersions,
} from "@/lib/architecture/merge-architecture-diagram-versions";
import { buildArchitectureDiagramWalkthrough } from "@/lib/architecture/build-architecture-diagram-walkthrough";
import { summarizeArchitectureDiagramProvenance } from "@/lib/architecture/architecture-diagram-provenance";
import { formatArchitectureDiagramMissingExplanation } from "@/lib/architecture/architecture-diagram-readiness";
import {
  activateArchitectureDiagramVersion,
  appendArchitectureDiagramVersion,
  getActiveArchitectureDiagramVersion,
  readArchitectureDiagramCache,
  setArchitectureDiagramNodeOverrides,
  shouldRegenerateArchitectureDiagram,
} from "@/lib/architecture/architecture-diagram-storage";
import { resolveArchitectureDiagramNodeLabel } from "@/lib/architecture/architecture-findings-dual-pane";
import type {
  ArchitectureDiagramGenerationResult,
  ArchitectureDiagramModel,
  ArchitectureDiagramNode,
  ArchitectureDiagramVersionSource,
} from "@/lib/architecture/architecture-diagram-types";
import type { ArchitectureDiagramElementKind } from "@/lib/architecture/architecture-diagram-provenance";
import {
  architectureDiagramSelectionHrefFromSearch,
  architectureDiagramSelectionUrlNeedsCleanup,
  parseArchitectureDiagramSelectionFromSearch,
  resolveArchitectureDiagramCommittedSearch,
} from "@/lib/architecture/architecture-diagram-selection-url";
import { resolveArchitectureDiagramSelectionFromUrl } from "@/lib/architecture/architecture-diagram-selection-url-sync";
import { commitHrefIfChanged, readWindowLocationSearch } from "@/lib/navigation/replace-if-href-changed";
import type { ArchitectureCreationUserAssertions } from "@/lib/architecture/architecture-structured-content-types";
import {
  GRAPH_VIEW_MODEL_EXPORT_OPEN_REVIEW_DISCLAIMER,
  downloadBrowserTextFile,
  safeGraphExportFilenameSegment,
} from "@/lib/graph-view-model-export";
import { runCollateralSealedManifestCopyBlockedReason } from "@/lib/runs/run-collateral-sealed-manifest-guard";
import { useDocumentDarkMode } from "@/lib/use-document-dark-mode";

export type ArchitectureDiagramPanelProps = {
  readonly runId: string;
  readonly manifestVersion?: string | null;
  readonly architectureName: string;
  readonly sourceText: string;
  readonly userAssertions: ArchitectureCreationUserAssertions | null;
  readonly canEdit: boolean;
  readonly clarifyHref?: string;
  readonly onClarificationsNavigate?: () => void;
  readonly variant?: "full" | "preview";
  readonly onOpenFull?: () => void;
  readonly onUnconfirmedInferredCountChange?: (count: number) => void;
  /** TB-2201 — select provenance node when findings dual-pane highlights a component. */
  readonly highlightedNodeId?: string | null;
  /** TB-2201 — publish active node ids/labels for finding ↔ diagram selection sync. */
  readonly onDiagramNodesChange?: (nodes: readonly { id: string; label: string }[]) => void;
  /** When Do this next owns the page primary, keep tab-scoped follow-ons as outline actions. */
  readonly pagePrimaryOwnedElsewhere?: boolean;
};

export type PanelPhase = "idle" | "loading" | "ready" | "insufficient" | "invalid" | "error";


function diagramUrlEditorOpenAllowed(runId: string, canEdit: boolean): boolean {
  if (!canEdit) {
    return false;
  }

  const activeVersion = getActiveArchitectureDiagramVersion(readArchitectureDiagramCache(runId));

  return activeVersion?.source !== "user-edit";
}
function resolvePanelDiagramSelectionSearch(routerSearchKey: string): string {
  return resolveArchitectureDiagramCommittedSearch(routerSearchKey, readWindowLocationSearch());
}

export function useArchitectureDiagramPanel(props: ArchitectureDiagramPanelProps) {
  const variant = props.variant ?? "full";
  const pathname = usePathname() ?? `/architecture/reviews/${props.runId}`;
  const searchParams = useSearchParams();
  const diagramSelectionUrlKey = searchParams?.toString() ?? "";
  const [phase, setPhase] = useState<PanelPhase>("idle");
  const [mermaidSource, setMermaidSource] = useState<string | null>(null);
  const [textAlternative, setTextAlternative] = useState("");
  const [contentFingerprint, setContentFingerprint] = useState("");
  const [missingExplanation, setMissingExplanation] = useState("");
  const [diagramModel, setDiagramModel] = useState<ArchitectureDiagramModel | null>(null);
  const [editorOpen, setEditorOpen] = useState(false);
  const editorOpenRef = useRef(editorOpen);
  editorOpenRef.current = editorOpen;
  const [copied, setCopied] = useState(false);
  const [copyError, setCopyError] = useState<string | null>(null);
  const [storageWriteFailed, setStorageWriteFailed] = useState(false);
  const [liveModelSynced, setLiveModelSynced] = useState(true);
  const [selectedElementKind, setSelectedElementKind] = useState<ArchitectureDiagramElementKind | null>(null);
  const selectedElementKindRef = useRef(selectedElementKind);
  selectedElementKindRef.current = selectedElementKind;
  const [selectedElementId, setSelectedElementId] = useState<string | null>(null);
  const selectedElementIdRef = useRef(selectedElementId);
  selectedElementIdRef.current = selectedElementId;
  const [, setCacheVersion] = useState(0);
  const autoStartedRef = useRef(false);
  const previousHighlightedNodeIdRef = useRef<string | null | undefined>(undefined);
  const dark = useDocumentDarkMode();
  const onDiagramNodesChange = props.onDiagramNodesChange;
  const highlightedNodeId = props.highlightedNodeId;

  const syncDiagramSelectionToUrl = useCallback(
    (
      elementKind: ArchitectureDiagramElementKind | null,
      elementId: string | null,
      editorOpenNext: boolean,
    ): void => {
      commitHrefIfChanged(
        architectureDiagramSelectionHrefFromSearch(
          readWindowLocationSearch(),
          { elementKind, elementId, editorOpen: editorOpenNext },
          pathname,
        ),
        { notify: false },
      );
    },
    [pathname],
  );

  const setSelectedElementKindWithUrl = useCallback(
    (kind: ArchitectureDiagramElementKind | null) => {
      if (selectedElementKindRef.current === kind) {
        return;
      }

      selectedElementKindRef.current = kind;
      setSelectedElementKind(kind);
      syncDiagramSelectionToUrl(kind, selectedElementIdRef.current, editorOpenRef.current);
    },
    [syncDiagramSelectionToUrl],
  );

  const setSelectedElementIdWithUrl = useCallback(
    (id: string | null) => {
      if (selectedElementIdRef.current === id) {
        return;
      }

      selectedElementIdRef.current = id;
      setSelectedElementId(id);
      syncDiagramSelectionToUrl(selectedElementKindRef.current, id, editorOpenRef.current);
    },
    [syncDiagramSelectionToUrl],
  );

  const setEditorOpenWithUrl = useCallback(
    (open: boolean) => {
      if (editorOpenRef.current === open) {
        return;
      }

      editorOpenRef.current = open;
      setEditorOpen(open);
      syncDiagramSelectionToUrl(selectedElementKindRef.current, selectedElementIdRef.current, open);
    },
    [syncDiagramSelectionToUrl],
  );

  const selectDiagramElementWithUrl = useCallback(
    (kind: ArchitectureDiagramElementKind | null, id: string | null) => {
      selectedElementKindRef.current = kind;
      selectedElementIdRef.current = id;
      setSelectedElementKind(kind);
      setSelectedElementId(id);
      syncDiagramSelectionToUrl(kind, id, editorOpenRef.current);
    },
    [syncDiagramSelectionToUrl],
  );

  const applyDiagramSelectionFromSearch = useCallback(
    (search: string): void => {
      const url = parseArchitectureDiagramSelectionFromSearch(search);
      const resolvedFromUrl = resolveArchitectureDiagramSelectionFromUrl(url, diagramModel);
      const editorAllowed = diagramUrlEditorOpenAllowed(props.runId, props.canEdit);
      const resolved = editorAllowed
        ? resolvedFromUrl
        : { ...resolvedFromUrl, editorOpen: false };

      selectedElementKindRef.current = resolved.elementKind;
      selectedElementIdRef.current = resolved.elementId;
      editorOpenRef.current = resolved.editorOpen;
      setSelectedElementKind(resolved.elementKind);
      setSelectedElementId(resolved.elementId);
      setEditorOpen(resolved.editorOpen);

      if (!editorAllowed && url.editorOpen) {
        syncDiagramSelectionToUrl(resolved.elementKind, resolved.elementId, false);
      } else if (architectureDiagramSelectionUrlNeedsCleanup(url)) {
        syncDiagramSelectionToUrl(resolved.elementKind, resolved.elementId, resolved.editorOpen);
      }
    },
    [diagramModel, props.canEdit, props.runId, syncDiagramSelectionToUrl],
  );

  const applyDiagramSelectionFromRouter = useCallback((): void => {
    const selectionSearch = resolvePanelDiagramSelectionSearch(diagramSelectionUrlKey);
    const normalized = selectionSearch.startsWith("?") ? selectionSearch : "?" + selectionSearch;
    applyDiagramSelectionFromSearch(normalized);
  }, [applyDiagramSelectionFromSearch, diagramSelectionUrlKey]);

  const applyDiagramSelectionFromCommittedWindow = useCallback((): void => {
    applyDiagramSelectionFromSearch(readWindowLocationSearch());
  }, [applyDiagramSelectionFromSearch]);

  useEffect(() => {
    applyDiagramSelectionFromRouter();
  }, [applyDiagramSelectionFromRouter, diagramSelectionUrlKey]);

  useEffect(() => {
    window.addEventListener("popstate", applyDiagramSelectionFromCommittedWindow);

    return () => {
      window.removeEventListener("popstate", applyDiagramSelectionFromCommittedWindow);
    };
  }, [applyDiagramSelectionFromCommittedWindow]);

  useEffect(() => {
    if (diagramModel === null) {
      onDiagramNodesChange?.([]);
      return;
    }

    const nodes = diagramModel.nodes
      .filter((node) => !node.removed)
      .map((node) => ({ id: node.id, label: resolveArchitectureDiagramNodeLabel(node.label) }));
    onDiagramNodesChange?.(nodes);
  }, [diagramModel, onDiagramNodesChange]);

  // Findings dual-pane sets highlightedNodeId after the model is already loaded.
  useEffect(() => {
    if (highlightedNodeId === null || highlightedNodeId === undefined) {
      return;
    }

    const urlDiagramSelection = parseArchitectureDiagramSelectionFromSearch(
      resolvePanelDiagramSelectionSearch(diagramSelectionUrlKey),
    );
    const committedDiagramId = (urlDiagramSelection.elementId ?? "").trim();
    const highlightedNodeIdChanged =
      previousHighlightedNodeIdRef.current !== undefined
      && previousHighlightedNodeIdRef.current !== highlightedNodeId;

    previousHighlightedNodeIdRef.current = highlightedNodeId;

    if (
      !highlightedNodeIdChanged
      && urlDiagramSelection.elementKind !== null
      && committedDiagramId.length > 0
    ) {
      return;
    }

    const id = highlightedNodeId.trim();

    if (id.length === 0 || diagramModel === null) {
      return;
    }

    const exists = diagramModel.nodes.some((node) => node.id === id && !node.removed);

    if (!exists) {
      return;
    }

    setSelectedElementKind("node");
    setSelectedElementId(id);
    selectedElementKindRef.current = "node";
    selectedElementIdRef.current = id;
    syncDiagramSelectionToUrl("node", id, editorOpenRef.current);
  }, [diagramModel, diagramSelectionUrlKey, highlightedNodeId, syncDiagramSelectionToUrl]);

  const cache = readArchitectureDiagramCache(props.runId);
  const versions = cache?.versions ?? [];
  const activeVersionId = cache?.activeVersionId ?? null;
  const activeVersion = getActiveArchitectureDiagramVersion(cache);
  const inferredReviewLocked = activeVersion?.source === "user-edit";
  const diagramVersionSource: ArchitectureDiagramVersionSource | null = activeVersion?.source ?? null;


  useEffect(() => {
    if (!diagramUrlEditorOpenAllowed(props.runId, props.canEdit)) {
      if (!editorOpenRef.current) {
        return;
      }

      editorOpenRef.current = false;
      setEditorOpen(false);
      syncDiagramSelectionToUrl(
        selectedElementKindRef.current,
        selectedElementIdRef.current,
        false,
      );
    }
  }, [inferredReviewLocked, props.canEdit, props.runId, syncDiagramSelectionToUrl]);
  const displayMermaidSource = useMemo(() => {
    if (mermaidSource === null) {
      return null;
    }

    if (!liveModelSynced || inferredReviewLocked || diagramModel === null) {
      return mermaidSource;
    }

    return architectureDiagramModelToMermaid(diagramModel, { dark });
  }, [dark, diagramModel, inferredReviewLocked, liveModelSynced, mermaidSource]);

  const runGeneration = useCallback(
    async (forceRegenerate: boolean) => {
      setPhase("loading");

      try {
        const latestCache = readArchitectureDiagramCache(props.runId);
        const result = await generateArchitectureDiagramAsync(
          props.sourceText,
          props.architectureName,
          props.userAssertions,
          latestCache?.nodeOverrides ?? [],
          latestCache?.edgeOverrides ?? [],
        );
        setContentFingerprint(result.contentFingerprint);

        if (!result.readiness.sufficient || result.mermaidSource === null) {
          setMissingExplanation(formatArchitectureDiagramMissingExplanation(result.readiness.missingCategories));
          const cachedOnInsufficient = getActiveArchitectureDiagramVersion(latestCache);

          if (cachedOnInsufficient !== null) {
            setMermaidSource(cachedOnInsufficient.mermaidSource);
            setContentFingerprint(cachedOnInsufficient.contentFingerprint);
            setLiveModelSynced(cachedOnInsufficient.source !== "user-edit");
          } else {
            setMermaidSource(null);
          }

          setDiagramModel(null);
          setPhase("insufficient");
          return;
        }

        const cachedActive = getActiveArchitectureDiagramVersion(latestCache);
        const useCache =
          !forceRegenerate &&
          !shouldRegenerateArchitectureDiagram(latestCache, result.contentFingerprint, false) &&
          cachedActive !== null;

        if (useCache) {
          setMermaidSource(cachedActive.mermaidSource);
          setTextAlternative(result.textAlternative);
          setDiagramModel(result.model);
          setLiveModelSynced(cachedActive.source !== "user-edit");
          setPhase(isValidMermaidArchitectureDiagram(cachedActive.mermaidSource) ? "ready" : "invalid");
          return;
        }


        if (!forceRegenerate && cachedActive?.source === "user-edit") {
          setDiagramModel(result.model);
          setTextAlternative(result.textAlternative);
          setMermaidSource(cachedActive.mermaidSource);
          setContentFingerprint(cachedActive.contentFingerprint);
          setLiveModelSynced(false);
          setPhase(isValidMermaidArchitectureDiagram(cachedActive.mermaidSource) ? "ready" : "invalid");
          return;
        }

        const appendResult = appendArchitectureDiagramVersion({
          runId: props.runId,
          contentFingerprint: result.contentFingerprint,
          mermaidSource: result.mermaidSource,
          source: forceRegenerate ? "regenerated" : "generated",
          label: forceRegenerate ? "Regenerated diagram" : "Generated diagram",
          nodeOverrides: latestCache?.nodeOverrides ?? [],
          edgeOverrides: latestCache?.edgeOverrides ?? [],
        });
        setStorageWriteFailed(appendResult.writeFailed);
        setCacheVersion((current) => current + 1);
        setMermaidSource(result.mermaidSource);
        setTextAlternative(result.textAlternative);
        setDiagramModel(result.model);
        setLiveModelSynced(true);
        setPhase(isValidMermaidArchitectureDiagram(result.mermaidSource) ? "ready" : "invalid");
      } catch {
        setMermaidSource(null);
        setDiagramModel(null);
        setLiveModelSynced(true);
        setPhase("error");
      }
    },
    [props.architectureName, props.runId, props.sourceText, props.userAssertions],
  );

  const reloadDiagramModelForActiveVersion = useCallback(
    async () => {
      setPhase("loading");

      try {
        const latestCache = readArchitectureDiagramCache(props.runId);
        const cachedActive = getActiveArchitectureDiagramVersion(latestCache);

        if (cachedActive === null) {
          setPhase("error");
          return;
        }

        const result = await generateArchitectureDiagramAsync(
          props.sourceText,
          props.architectureName,
          props.userAssertions,
          latestCache?.nodeOverrides ?? [],
          latestCache?.edgeOverrides ?? [],
        );

        if (!result.readiness.sufficient || result.mermaidSource === null) {
          setMissingExplanation(formatArchitectureDiagramMissingExplanation(result.readiness.missingCategories));
          setMermaidSource(cachedActive.mermaidSource);
          setContentFingerprint(cachedActive.contentFingerprint);
          setLiveModelSynced(cachedActive.source !== "user-edit");
          setDiagramModel(null);
          setPhase("insufficient");
          return;
        }

        const activeAfterReload = getActiveArchitectureDiagramVersion(readArchitectureDiagramCache(props.runId));

        if (activeAfterReload === null) {
          setPhase("error");
          return;
        }

        setDiagramModel(result.model);
        setTextAlternative(result.textAlternative);
        setMermaidSource(activeAfterReload.mermaidSource);
        setContentFingerprint(activeAfterReload.contentFingerprint);
        setLiveModelSynced(activeAfterReload.source !== "user-edit");
        setPhase(isValidMermaidArchitectureDiagram(activeAfterReload.mermaidSource) ? "ready" : "invalid");
      } catch {
        setMermaidSource(null);
        setDiagramModel(null);
        setLiveModelSynced(true);
        setPhase("error");
      }
    },
    [props.architectureName, props.runId, props.sourceText, props.userAssertions],
  );
  useEffect(() => {
    if (autoStartedRef.current) {
      return;
    }

    autoStartedRef.current = true;
    void runGeneration(false);
  }, [runGeneration]);

  const unconfirmedInferredCount = useMemo(
    () => summarizeArchitectureDiagramProvenance(diagramModel).unconfirmedInferredCount,
    [diagramModel],
  );

  const diagramWalkthrough = useMemo(
    () => buildArchitectureDiagramWalkthrough(diagramModel),
    [diagramModel],
  );

  useEffect(() => {
    props.onUnconfirmedInferredCountChange?.(unconfirmedInferredCount);
  }, [unconfirmedInferredCount, props.onUnconfirmedInferredCountChange]);

  const diagramCameraFocusSeedId = useMemo(() => {
    if (selectedElementKind === "node") {
      const selected = selectedElementId?.trim() ?? "";

      if (selected.length > 0) {
        return selected;
      }
    }

    const highlighted = highlightedNodeId?.trim() ?? "";

    if (highlighted.length > 0) {
      return highlighted;
    }

    return "";
  }, [highlightedNodeId, selectedElementId, selectedElementKind]);

  const diagramCameraFocusNodeIds = useMemo(
    () => resolveDiagramCameraFocusNodeIdsFromArchitectureModel(diagramCameraFocusSeedId, diagramModel),
    [diagramCameraFocusSeedId, diagramModel],
  );

  const [diagramCameraFocusNonce, setDiagramCameraFocusNonce] = useState(0);

  useEffect(() => {
    if (diagramCameraFocusNodeIds.length === 0) {
      return;
    }

    setDiagramCameraFocusNonce((current) => current + 1);
  }, [diagramCameraFocusNodeIds.length, diagramCameraFocusSeedId]);

  const copyMermaid = useCallback(async () => {
    if (mermaidSource === null) {
      return;
    }

    const blockedReason = runCollateralSealedManifestCopyBlockedReason({
      runId: props.runId,
      manifestVersion: props.manifestVersion,
    });

    if (blockedReason !== null) {
      setCopyError(blockedReason);
      return;
    }

    setCopyError(null);

    const exportMermaidSource = displayMermaidSource ?? mermaidSource;

    const exportBody = `%% ${GRAPH_VIEW_MODEL_EXPORT_OPEN_REVIEW_DISCLAIMER}\n${exportMermaidSource}`;

    try {
      await navigator.clipboard.writeText(exportBody);
      setCopied(true);
      window.setTimeout(() => setCopied(false), 2000);
    } catch {
      setCopied(false);
      setCopyError("Clipboard unavailable — select the Mermaid source and copy manually.");
    }
  }, [displayMermaidSource, mermaidSource, props.manifestVersion, props.runId]);

  const downloadMermaid = useCallback(() => {
    if (mermaidSource === null) {
      return;
    }

    const blockedReason = runCollateralSealedManifestCopyBlockedReason({
      runId: props.runId,
      manifestVersion: props.manifestVersion,
    });

    if (blockedReason !== null) {
      setCopyError(blockedReason);
      return;
    }

    setCopyError(null);

    downloadBrowserTextFile(
      `${safeGraphExportFilenameSegment(props.runId)}-architecture-diagram.mmd`,
      `%% ${GRAPH_VIEW_MODEL_EXPORT_OPEN_REVIEW_DISCLAIMER}\n${displayMermaidSource ?? mermaidSource}`,
      "text/plain;charset=utf-8",
    );
  }, [displayMermaidSource, mermaidSource, props.manifestVersion, props.runId]);

  const handleNodeOverride = useCallback(
    (nodes: readonly ArchitectureDiagramNode[]) => {
      if (inferredReviewLocked) {
        return;
      }

      const written = setArchitectureDiagramNodeOverrides(props.runId, nodes, cache?.edgeOverrides ?? []);

      if (written === null) {
        setStorageWriteFailed(true);
        return;
      }

      setCacheVersion((current) => current + 1);
      void runGeneration(true);
    },
    [cache?.edgeOverrides, inferredReviewLocked, props.runId, runGeneration],
  );

  const clarifyArchitectureVariant: "outline" | "primary" =
    props.pagePrimaryOwnedElsewhere === true ? "outline" : "primary";

  const onSaveMermaid = useCallback(
    (nextSource: string) => {
      const appendResult = appendArchitectureDiagramVersion({
        runId: props.runId,
        contentFingerprint,
        mermaidSource: nextSource,
        source: "user-edit",
        label: "Edited diagram",
      });
      setStorageWriteFailed(appendResult.writeFailed);
      setCacheVersion((current) => current + 1);
      setMermaidSource(nextSource);
      setLiveModelSynced(false);
      setPhase(isValidMermaidArchitectureDiagram(nextSource) ? "ready" : "invalid");
      void reloadDiagramModelForActiveVersion();
    },
    [contentFingerprint, props.runId, reloadDiagramModelForActiveVersion],
  );

  const onActivateVersion = useCallback(
    (versionId: string) => {
      activateArchitectureDiagramVersion(props.runId, versionId);
      setCacheVersion((current) => current + 1);
      const activated = readArchitectureDiagramCache(props.runId);
      const version = activated?.versions.find((entry) => entry.versionId === versionId);

      if (version !== undefined) {
        setContentFingerprint(activated?.contentFingerprint ?? version.contentFingerprint);
        setMermaidSource(version.mermaidSource);
        setLiveModelSynced(version.source !== "user-edit");
        setPhase(isValidMermaidArchitectureDiagram(version.mermaidSource) ? "ready" : "invalid");
        void reloadDiagramModelForActiveVersion();
      }
    },
    [props.runId, reloadDiagramModelForActiveVersion],
  );

  const applyAcceptedPatches = useCallback(
    (patches: readonly ArchitectureDiagramPatch[]) => {
      if (diagramModel === null || patches.length === 0 || inferredReviewLocked || !props.canEdit) {
        return;
      }

      const acceptedPatches = finalizeArchitectureDiagramPatchesForAccept(patches);
      const applied = applyArchitectureDiagramPatches(diagramModel, acceptedPatches);
      // Accept only the proposed edits. Existing inferred nodes retain their own review state.
      const nextModel = applied.model;
      const nextMermaid = architectureDiagramModelToMermaid(nextModel, { dark });
      const appendResult = appendArchitectureDiagramVersion({
        runId: props.runId,
        contentFingerprint,
        mermaidSource: nextMermaid,
        source: "user-edit",
        label: "Described diagram change",
      });

      setStorageWriteFailed(appendResult.writeFailed);
      setCacheVersion((current) => current + 1);
      setDiagramModel(nextModel);
      setMermaidSource(nextMermaid);
      setLiveModelSynced(true);
      setPhase(isValidMermaidArchitectureDiagram(nextMermaid) ? "ready" : "invalid");
    },
    [contentFingerprint, dark, diagramModel, inferredReviewLocked, props.canEdit, props.runId],
  );

  const previewIncomingGeneration = useCallback(async (): Promise<ArchitectureDiagramGenerationResult | null> => {
    const latestCache = readArchitectureDiagramCache(props.runId);

    try {
      return await generateArchitectureDiagramAsync(
        props.sourceText,
        props.architectureName,
        props.userAssertions,
        latestCache?.nodeOverrides ?? [],
        latestCache?.edgeOverrides ?? [],
      );
    } catch {
      return null;
    }
  }, [props.architectureName, props.runId, props.sourceText, props.userAssertions]);

  const commitMergedRegenerate = useCallback(
    (
      userModel: ArchitectureDiagramModel,
      incomingModel: ArchitectureDiagramModel,
      takeIncomingConflictIds: readonly string[] = [],
    ) => {
      const merged = mergeArchitectureDiagramVersions({ user: userModel, incoming: incomingModel });
      const resolvedModel = applyIncomingLabelResolutionsToMergedModel(
        merged.merged,
        merged.conflicts,
        takeIncomingConflictIds,
      );
      const nextMermaid = architectureDiagramModelToMermaid(resolvedModel, { dark });
      const appendResult = appendArchitectureDiagramVersion({
        runId: props.runId,
        contentFingerprint,
        mermaidSource: nextMermaid,
        source: "regenerated",
        label: "Merged regenerate",
      });

      setStorageWriteFailed(appendResult.writeFailed);
      setCacheVersion((current) => current + 1);
      setDiagramModel(resolvedModel);
      setMermaidSource(nextMermaid);
      setLiveModelSynced(true);
      setPhase(isValidMermaidArchitectureDiagram(nextMermaid) ? "ready" : "invalid");
    },
    [contentFingerprint, dark, props.runId],
  );

  return {
    variant,
    phase,
    mermaidSource,
    textAlternative,
    missingExplanation,
    diagramModel,
    editorOpen,
    setEditorOpen: setEditorOpenWithUrl,
    copied,
    copyError,
    storageWriteFailed,
    selectedElementKind,
    setSelectedElementKind: setSelectedElementKindWithUrl,
    selectedElementId,
    setSelectedElementId: setSelectedElementIdWithUrl,
    selectDiagramElementWithUrl,
    versions,
    activeVersionId,
    inferredReviewLocked,
    diagramVersionSource,
    displayMermaidSource,
    liveModelSynced,
    runGeneration,
    copyMermaid,
    downloadMermaid,
    handleNodeOverride,
    clarifyArchitectureVariant,
    onSaveMermaid,
    onActivateVersion,
    applyAcceptedPatches,
    previewIncomingGeneration,
    commitMergedRegenerate,
    canEdit: props.canEdit,
    runId: props.runId,
    clarifyHref: props.clarifyHref,
    onClarificationsNavigate: props.onClarificationsNavigate,
    onOpenFull: props.onOpenFull,
    pagePrimaryOwnedElsewhere: props.pagePrimaryOwnedElsewhere,
    versionsCount: versions.length,
    unconfirmedInferredCount,
    diagramCameraFocusNodeIds,
    diagramCameraFocusNonce,
    diagramWalkthrough,
  };
}

export type ArchitectureDiagramPanelState = ReturnType<typeof useArchitectureDiagramPanel>;
