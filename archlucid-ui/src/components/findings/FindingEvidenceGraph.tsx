"use client";
import { cn } from "@/lib/utils";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";

import { usePathname } from "next/navigation";
import { useEffect, useMemo, useState } from "react";
import ReactFlow, {
  Background,
  BackgroundVariant,
  Controls,
  ReactFlowProvider,
  useReactFlow,
} from "reactflow";
import "reactflow/dist/style.css";

import { FindingEvidenceGraphOutline } from "@/components/findings/FindingEvidenceGraphOutline";
import { OperatorApiProblem } from "@/components/operator/OperatorApiProblem";
import { OperatorEmptyState, OperatorLoadingNotice } from "@/components/operator/OperatorShellMessage";
import { Button } from "@/components/ui/button";
import {
  applyFindingEvidenceGraphHighlight,
  defaultFindingEvidenceGraphPresentationMode,
  defaultFindingEvidenceGraphViewMode,
  resolveFindingEvidenceGraphViewModel,
  type FindingEvidenceGraphViewMode,
} from "@/lib/findings/finding-evidence-graph-highlight";
import {
  FINDING_EVIDENCE_GRAPH_PRESENTATION_PARAM,
  FINDING_EVIDENCE_GRAPH_VIEW_PARAM,
  findingEvidenceGraphViewHrefFromSearch,
  parseFindingEvidenceGraphPresentationFromSearch,
  parseFindingEvidenceGraphViewFromSearch,
  type FindingEvidenceGraphViewUrlState,
} from "@/lib/findings/finding-evidence-graph-view-url";
import type { ApiLoadFailureState } from "@/lib/api-load-failure";
import { loadArchitectureGraphViewModel } from "@/lib/load-architecture-graph-view-model";
import { commitHrefIfChanged, readWindowLocationSearch } from "@/lib/navigation/replace-if-href-changed";
import { mapGraphToReactFlow } from "@/lib/graph-mapper";
import { useInpOffloadTask } from "@/lib/workers/inp-offload-client";
import { useWorkspaceMode } from "@/components/WorkspaceModeProvider";
import { resolveReviewUrlStatePathname } from "@/lib/architecture/review-url-state-pathname";
import type { GraphViewModel } from "@/types/graph";

export type FindingEvidenceGraphProps = {
  readonly runId: string;
  readonly graphNodeIdsExamined: readonly string[];
};

function GraphFitViewOnChange(props: { nodeCount: number; edgeCount: number; viewMode: FindingEvidenceGraphViewMode }) {
  const { fitView } = useReactFlow();

  useEffect(() => {
    if (props.nodeCount === 0) {
      return;
    }

    let canceled = false;
    const outer = window.requestAnimationFrame(() => {
      window.requestAnimationFrame(() => {
        if (!canceled) {
          void fitView({ padding: 0.12, maxZoom: 1.4, duration: 220 });
        }
      });
    });

    return () => {
      canceled = true;
      window.cancelAnimationFrame(outer);
    };
  }, [props.nodeCount, props.edgeCount, props.viewMode, fitView]);

  return null;
}

const FINDING_EVIDENCE_GRAPH_ARCHITECTURE_EMPTY_TITLE =
  "No architecture graph nodes stored" as const;

const FINDING_EVIDENCE_GRAPH_EXAMINED_IDS_NO_MATCH_TITLE =
  "Examined nodes not on graph" as const;

const FINDING_EVIDENCE_GRAPH_ARCHITECTURE_EMPTY_COPY =
  "No architecture graph nodes were stored for this review." as const;

const FINDING_EVIDENCE_GRAPH_EXAMINED_IDS_NO_MATCH_COPY =
  "Stored examined node ids for this finding do not match any node on the architecture graph for this review." as const;

const FINDING_EVIDENCE_GRAPH_REASONING_PATH_HELPER =
  "Teal marks node ids stored on this finding's trace. One-hop neighbors are shown for context and were not stored as the examined path." as const;

const FINDING_EVIDENCE_GRAPH_CONTEXT_HELPER =
  "Architecture graph slice for this review, with stored examined node ids marked in teal." as const;

function FindingEvidenceGraphCanvas(props: {
  readonly graph: GraphViewModel;
  readonly graphNodeIdsExamined: readonly string[];
  readonly viewMode: FindingEvidenceGraphViewMode;
}) {
  const offloadPayload = useMemo(
    () => ({
      graph: props.graph,
      graphNodeIdsExamined: props.graphNodeIdsExamined,
      viewMode: props.viewMode,
    }),
    [props.graph, props.graphNodeIdsExamined, props.viewMode],
  );

  const offloadKey = `${props.viewMode}:${props.graphNodeIdsExamined.join(",")}:${props.graph.nodeCount}:${props.graph.edgeCount}`;
  const { result: highlighted, pending } = useInpOffloadTask(
    "findingEvidenceGraphPrep",
    offloadPayload,
    offloadKey,
  );

  const fallbackHighlighted = useMemo(() => {
    const filteredGraph = resolveFindingEvidenceGraphViewModel(
      props.graph,
      props.graphNodeIdsExamined,
      props.viewMode,
    );
    const mapped = mapGraphToReactFlow(filteredGraph, "operator");

    return applyFindingEvidenceGraphHighlight(
      mapped.nodes,
      mapped.edges,
      props.graphNodeIdsExamined,
      props.viewMode,
    );
  }, [props.graph, props.graphNodeIdsExamined, props.viewMode]);

  const rendered = highlighted ?? fallbackHighlighted;

  if (pending && highlighted === null) {
    return (
      <OperatorLoadingNotice>
        <strong>Preparing evidence graph…</strong>
      </OperatorLoadingNotice>
    );
  }

  if (rendered.nodes.length === 0) {
    const architectureGraphEmpty = props.graph.nodeCount === 0;

    return (
      <OperatorEmptyState
        title={
          architectureGraphEmpty
            ? FINDING_EVIDENCE_GRAPH_ARCHITECTURE_EMPTY_TITLE
            : FINDING_EVIDENCE_GRAPH_EXAMINED_IDS_NO_MATCH_TITLE
        }
      >
        <p className={cn("m-0", OPERATOR_TYPOGRAPHY.body)}>
          {architectureGraphEmpty
            ? FINDING_EVIDENCE_GRAPH_ARCHITECTURE_EMPTY_COPY
            : FINDING_EVIDENCE_GRAPH_EXAMINED_IDS_NO_MATCH_COPY}
        </p>
      </OperatorEmptyState>
    );
  }

  return (
    <div
      className="h-[min(42vh,360px)] min-h-[240px] w-full rounded-md border border-neutral-200 bg-neutral-50 dark:border-neutral-700 dark:bg-neutral-950/40"
      data-testid="finding-evidence-graph-canvas"
    >
      <ReactFlowProvider>
        <ReactFlow
          nodes={rendered.nodes}
          edges={rendered.edges}
          fitView
          fitViewOptions={{ padding: 0.12, maxZoom: 1.4 }}
          minZoom={0.15}
          maxZoom={1.6}
          nodesDraggable={false}
          nodesConnectable={false}
          elementsSelectable={false}
          proOptions={{ hideAttribution: true }}
        >
          <GraphFitViewOnChange
            nodeCount={rendered.nodes.length}
            edgeCount={rendered.edges.length}
            viewMode={props.viewMode}
          />
          <Controls showInteractive={false} />
          <Background variant={BackgroundVariant.Dots} gap={18} size={1} className="opacity-50" />
        </ReactFlow>
      </ReactFlowProvider>
    </div>
  );
}

function readEvidenceGraphViewFromSearch(search: string): FindingEvidenceGraphViewUrlState {
  const params = new URLSearchParams(search);

  return {
    viewMode: parseFindingEvidenceGraphViewFromSearch(params.get(FINDING_EVIDENCE_GRAPH_VIEW_PARAM)),
    presentationMode: parseFindingEvidenceGraphPresentationFromSearch(
      params.get(FINDING_EVIDENCE_GRAPH_PRESENTATION_PARAM),
    ),
  };
}

/**
 * Interactive evidence graph for a finding: highlights `graphNodeIdsExamined` on the run architecture graph.
 */
export function FindingEvidenceGraph(props: FindingEvidenceGraphProps) {
  const { runId, graphNodeIdsExamined } = props;
  const pathname = resolveReviewUrlStatePathname(usePathname(), runId);
  const { isWorkingMode, mounted: workspaceMounted } = useWorkspaceMode();
  const workingMode = workspaceMounted && isWorkingMode;
  const [graph, setGraph] = useState<GraphViewModel | null>(null);
  const [loadNote, setLoadNote] = useState<string | null>(null);
  const [failure, setFailure] = useState<ApiLoadFailureState | null>(null);
  const [loading, setLoading] = useState<boolean>(false);
  const [urlView, setUrlView] = useState(() => readEvidenceGraphViewFromSearch(readWindowLocationSearch()));
  const viewMode = urlView.viewMode ?? defaultFindingEvidenceGraphViewMode(graphNodeIdsExamined.length);
  const presentationMode = urlView.presentationMode ?? defaultFindingEvidenceGraphPresentationMode(workingMode);

  function updateEvidenceGraphView(update: Partial<FindingEvidenceGraphViewUrlState>): void {
    const search = readWindowLocationSearch();
    const next = { ...readEvidenceGraphViewFromSearch(search), ...update };
    const href = findingEvidenceGraphViewHrefFromSearch(search, next, pathname);
    commitHrefIfChanged(`${href}${window.location.hash}`, { notify: false });
    setUrlView(next);
  }

  useEffect(() => {
    const syncEvidenceGraphViewFromUrl = () => {
      setUrlView(readEvidenceGraphViewFromSearch(readWindowLocationSearch()));
    };

    syncEvidenceGraphViewFromUrl();
    window.addEventListener("popstate", syncEvidenceGraphViewFromUrl);

    return () => {
      window.removeEventListener("popstate", syncEvidenceGraphViewFromUrl);
    };
  }, [pathname]);

  useEffect(() => {
    let canceled = false;

    void (async () => {
      setLoading(true);
      setFailure(null);
      setGraph(null);
      setLoadNote(null);

      const result = await loadArchitectureGraphViewModel(runId);

      if (canceled) {
        return;
      }

      if (!result.ok) {
        if (result.kind === "failure") {
          setFailure(result.failure);
        } else {
          setFailure({ message: result.message, problem: null, correlationId: null, httpStatus: null, retryAfterSeconds: null });
        }

        setLoading(false);

        return;
      }

      setGraph(result.graph);
      setLoadNote(result.note);
      setLoading(false);
    })();

    return () => {
      canceled = true;
    };
  }, [runId, graphNodeIdsExamined.length]);

  if (graphNodeIdsExamined.length === 0) {
    return (
      <p className={cn("m-0 text-neutral-600 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.body)} data-testid="finding-evidence-graph-empty">
        Examined node list was empty on this trace.
      </p>
    );
  }

  return (
    <section className="space-y-3" data-testid="finding-evidence-graph">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <p className={cn("m-0 text-neutral-600 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.helper)}>
          {viewMode === "reasoningPath"
            ? FINDING_EVIDENCE_GRAPH_REASONING_PATH_HELPER
            : FINDING_EVIDENCE_GRAPH_CONTEXT_HELPER}
        </p>
        <Button
          type="button"
          size="sm"
          variant="outline"
          aria-pressed={presentationMode === "outline"}
          onClick={() => {
            updateEvidenceGraphView({ presentationMode: presentationMode === "outline" ? "graph" : "outline" });
          }}
        >
          {presentationMode === "outline" ? "Show graph view" : "Show list view"}
        </Button>
        <Button
          type="button"
          size="sm"
          variant="outline"
          aria-pressed={viewMode === "context"}
          onClick={() => {
            updateEvidenceGraphView({ viewMode: viewMode === "context" ? "reasoningPath" : "context" });
          }}
        >
          {viewMode === "context" ? "Show reasoning path only" : "Show surrounding context"}
        </Button>
      </div>

      {loadNote !== null ? (
        <p className={cn("m-0 text-amber-800 dark:text-amber-200", OPERATOR_TYPOGRAPHY.helper)} role="status">
          {loadNote}
        </p>
      ) : null}

      {loading ? (
        <OperatorLoadingNotice>
          <strong>Loading architecture graph…</strong>
        </OperatorLoadingNotice>
      ) : null}

      {failure !== null ? (
        <OperatorApiProblem
          problem={failure.problem}
          fallbackMessage={failure.message}
          correlationId={failure.correlationId}
          httpStatus={failure.httpStatus}
          retryAfterSeconds={failure.retryAfterSeconds}
        />
      ) : null}

      {!loading && failure === null && graph !== null ? (
        presentationMode === "outline" ? (
          <FindingEvidenceGraphOutline graph={graph} graphNodeIdsExamined={graphNodeIdsExamined} />
        ) : (
          <FindingEvidenceGraphCanvas
            graph={graph}
            graphNodeIdsExamined={graphNodeIdsExamined}
            viewMode={viewMode}
          />
        )
      ) : null}
    </section>
  );
}
