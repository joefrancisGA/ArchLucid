"use client";

import { usePathname } from "next/navigation";

import { GraphLoadedExperience } from "@/app/(operator)/insights/evidence-graph/_sections/GraphLoadedExperience";
import { GraphFetchStatusAlerts } from "@/app/(operator)/insights/evidence-graph/_sections/GraphFetchStatusAlerts";
import { GraphPickReviewBeforeCanvasStrip } from "@/app/(operator)/insights/evidence-graph/_sections/GraphPickReviewBeforeCanvasStrip";
import { WorkingGraphPickArchitectureEmptyState } from "@/components/insights/WorkingGraphPickArchitectureEmptyState";
import { WorkingInsightsArchitectureBindEmptyState } from "@/components/insights/WorkingInsightsArchitectureBindEmptyState";
import { readCachedLastOpenArchitectureId } from "@/lib/desk-continuity-preference";
import { resolveSystemNotJobWorkingGraphShowsUnscopedPeerEmpty } from "@/lib/system-not-job-graph-bound-to-open-package";
import { GraphIdlePlaceholder } from "@/app/(operator)/insights/evidence-graph/_sections/GraphIdlePlaceholder";
import { GraphArchitectureNoteBanner } from "@/app/(operator)/insights/evidence-graph/_sections/GraphArchitectureNoteBanner";
import type { useGraphPage } from "@/app/(operator)/insights/evidence-graph/_sections/use-graph-page";
import { ArchitectureGraphContradictionAside } from "@/components/architecture/ArchitectureGraphContradictionAside";
import { useRunDetailGraphContradictionAlternatives } from "@/lib/findings/use-run-detail-graph-contradiction-alternatives";

type GraphPageViewModel = ReturnType<typeof useGraphPage>;

export type GraphPageCanvasShellProps = {
  readonly vm: GraphPageViewModel;
};

function EvidenceGraphContradictionAnnotation(props: {
  readonly runId: string;
  readonly className?: string;
}): React.JSX.Element | null {
  const alternatives = useRunDetailGraphContradictionAlternatives(props.runId);

  return <ArchitectureGraphContradictionAside contradictionAlternatives={alternatives} className={props.className} />;
}

export function GraphPageCanvasShell(props: GraphPageCanvasShellProps): React.JSX.Element {
  const { vm } = props;
  const pathname = usePathname() ?? "/";
  const showUnscopedWorkingGraphEmpty = resolveSystemNotJobWorkingGraphShowsUnscopedPeerEmpty({
    workingMode: vm.workingMode,
    pathname,
    pinnedArchitectureId: vm.pinnedArchitectureId,
    lastOpenArchitectureId: readCachedLastOpenArchitectureId(),
  });

  if (showUnscopedWorkingGraphEmpty) {
    return <WorkingGraphPickArchitectureEmptyState />;
  }

  return (
    <>
      {vm.buyerGraphBody}
      {!vm.buyerPolishedShell ? (
        <GraphFetchStatusAlerts
          loading={vm.loading}
          loadFailure={vm.showLoadFailureAlert ? vm.loadFailure : null}
          malformedMessage={vm.malformedMessage}
          buyerPolishedShell={vm.buyerPolishedShell}
          runId={vm.runId}
          onRetry={() => {
            vm.setGraphLoadRequested(true);
            void vm.performGraphLoad();
          }}
          graphEndpointHint={vm.graphEndpointHint}
          graphMode={vm.mode}
        />
      ) : null}
      {!vm.buyerPolishedShell && vm.showArchitectureDeskEmpty && vm.architectureBindResult !== null ? (
        <WorkingInsightsArchitectureBindEmptyState
          bindResult={vm.architectureBindResult}
          tool="evidence-graph"
        />
      ) : null}
      {!vm.buyerPolishedShell &&
      vm.showReviewPickerBeforeCanvas &&
      !vm.architectureBindPending &&
      !vm.showArchitectureDeskEmpty ? (
        <GraphPickReviewBeforeCanvasStrip selectedReviewId={vm.runId} onSelectReview={vm.handleRunIdChange} />
      ) : null}
      {!vm.buyerPolishedShell && vm.showIdleCard && !vm.showReviewPickerBeforeCanvas ? (
        <GraphIdlePlaceholder graphIdlePreset={vm.graphIdlePreset} buyerPolishedShell={vm.buyerPolishedShell} />
      ) : null}
      {!vm.buyerPolishedShell && vm.architectureGraphNote ? (
        <GraphArchitectureNoteBanner graphMainColumnMaxClass={vm.graphMainColumnMaxClass} architectureGraphNote={vm.architectureGraphNote} />
      ) : null}
      {!vm.buyerPolishedShell && vm.effectiveGraph && vm.runId.trim().length > 0 ? (
        <>
          {vm.savedViewsBar}
          <EvidenceGraphContradictionAnnotation runId={vm.runId} className={vm.graphMainColumnMaxClass} />
          <GraphLoadedExperience
            buyerPolishedShell={vm.buyerPolishedShell}
            graphMainColumnMaxClass={vm.graphMainColumnMaxClass}
            graph={vm.effectiveGraph}
            demoUi={vm.demoUi}
            graphSurfaceKey={vm.graphSurfaceKey}
            typeFilter={vm.typeFilter}
            onTypeFilterChange={vm.handleTypeFilterChange}
            nodeTypes={vm.nodeTypes}
            runId={vm.runId}
            manifestVersion={vm.sealedManifestVersionForExport}
            mode={vm.mode}
            onModeChange={vm.setMode}
            loading={vm.loading}
            graphInteractiveReady={vm.graphInteractiveReady}
            onGraphInteractiveSurfaceReady={vm.handleGraphInteractiveSurfaceReady}
            controls={vm.controls}
            defaultSelectedGraphNodeId={vm.defaultSelectedGraphNodeId}
            presentationView={vm.presentationView}
            onPresentationViewChange={vm.setPresentationView}
            sampleGraphActive={vm.sampleGraphActive}
            operatorListFirst={vm.workingMode}
            pinnedArchitectureId={vm.pinnedArchitectureId}
          />
        </>
      ) : null}
    </>
  );
}
