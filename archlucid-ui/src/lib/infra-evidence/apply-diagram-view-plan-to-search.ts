import {
  infraDiagramsFilterHrefFromSearch,
  parseInfraDiagramsMermaidModeFromSearch,
} from "@/lib/infra-evidence/infra-evidence-diagrams-filter-url";
import type {
  ApplyDiagramViewPlanResult,
  DiagramViewPlan,
} from "@/lib/infra-evidence/diagram-view-plan-types";

export function isDiagramViewPlanValid(plan: DiagramViewPlan | null | undefined): boolean {
  if (plan == null) {
    return false;
  }

  const resolvedMode = parseInfraDiagramsMermaidModeFromSearch(plan.mermaidMode);

  if (resolvedMode.length === 0) {
    return false;
  }

  if (resolvedMode === "resourceGroup" && (plan.resourceGroupName?.trim().length ?? 0) === 0) {
    return false;
  }

  if (resolvedMode === "dependencyNeighborhood") {
    const hasSeed = (plan.seedNodeId?.trim().length ?? 0) > 0;
    const hasCloudResource = (plan.cloudResourceId?.trim().length ?? 0) > 0;

    if (!hasSeed && !hasCloudResource) {
      return false;
    }
  }

  return (plan.honestyLabel?.trim().length ?? 0) > 0;
}

export function applyDiagramViewPlanToSearch(
  currentSearch: string,
  plan: DiagramViewPlan,
): ApplyDiagramViewPlanResult {
  if (!isDiagramViewPlanValid(plan)) {
    return {
      href: infraDiagramsFilterHrefFromSearch(currentSearch, {}),
      error: "This view plan is not valid for the diagrams workbench.",
    };
  }

  let mermaidView = "";
  let seedNodeId = "";

  const resolvedMode = parseInfraDiagramsMermaidModeFromSearch(plan.mermaidMode);

  if (resolvedMode === "resourceGroup" && plan.resourceGroupName != null) {
    mermaidView = plan.resourceGroupName.trim();
  }

  if (resolvedMode === "dependencyNeighborhood" && (plan.seedNodeId?.trim().length ?? 0) > 0) {
    seedNodeId = plan.seedNodeId!.trim();
  }

  const fitTargetNodeId = plan.fitTargetNodeId?.trim() ?? "";

  if (fitTargetNodeId.length > 0) {
    seedNodeId = fitTargetNodeId;
  }

  const pathFrom = plan.pathFromNodeId?.trim() ?? "";
  const pathTo = plan.pathToNodeId?.trim() ?? "";

  const patch: {
    readonly mermaidMode?: string;
    readonly mermaidView?: string;
    readonly seedNodeId?: string;
    readonly pathFrom?: string;
    readonly pathTo?: string;
    readonly snapshotId?: string;
    readonly cloudResourceId?: string;
  } = {
    mermaidMode: resolvedMode,
    mermaidView,
    seedNodeId,
    ...(pathFrom.length > 0 ? { pathFrom } : {}),
    ...(pathTo.length > 0 ? { pathTo } : {}),
    ...((plan.snapshotId?.trim().length ?? 0) > 0 ? { snapshotId: plan.snapshotId!.trim() } : {}),
    ...((plan.cloudResourceId?.trim().length ?? 0) > 0 ? { cloudResourceId: plan.cloudResourceId!.trim() } : {}),
  };

  return {
    href: infraDiagramsFilterHrefFromSearch(currentSearch, patch),
    error: null,
  };
}
