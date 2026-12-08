import type { RemediationPrioritizedFinding } from "@/lib/remediation-factory-types";

export const REMEDIATION_FACTORY_PRIORITY_VIEW_VALUES = ["all", "ai-agent-exposure"] as const;

export type RemediationFactoryPriorityView = (typeof REMEDIATION_FACTORY_PRIORITY_VIEW_VALUES)[number];

export const REMEDIATION_FACTORY_PRIORITY_VIEW_PARAM = "priorityView" as const;

export function normalizeRemediationFactoryPriorityViewQuery(
  raw: string | null | undefined,
): RemediationFactoryPriorityView {
  const trimmed = raw?.trim() ?? "";

  if (trimmed === "ai-agent-exposure") {
    return "ai-agent-exposure";
  }

  return "all";
}

export function isRemediationFactoryPriorityViewFiltered(
  view: RemediationFactoryPriorityView,
): view is Exclude<RemediationFactoryPriorityView, "all"> {
  return view !== "all";
}

export function remediationFactoryPriorityViewLabel(view: RemediationFactoryPriorityView): string {
  switch (view) {
    case "ai-agent-exposure":
      return "AI agent exposure";
    case "all":
      return "All findings";
    default: {
      const _exhaustive: never = view;

      return _exhaustive;
    }
  }
}

export function remediationFactoryPriorityFindingMatchesView(
  view: RemediationFactoryPriorityView,
  row: Pick<RemediationPrioritizedFinding, "aiAgentExposure">,
): boolean {
  if (view === "all") {
    return true;
  }

  return row.aiAgentExposure === true;
}

export function computeRemediationFactoryPriorityViewCounts(
  rows: ReadonlyArray<Pick<RemediationPrioritizedFinding, "aiAgentExposure">>,
): Readonly<Record<RemediationFactoryPriorityView, number>> {
  const aiAgentExposure = rows.filter((row) => row.aiAgentExposure === true).length;

  return {
    all: rows.length,
    "ai-agent-exposure": aiAgentExposure,
  };
}