import type { RemediationPrioritizedFinding } from "@/lib/remediation-factory-types";

export const REMEDIATION_FACTORY_PRIORITY_VIEW_VALUES = [
  "all",
  "ai-agent-exposure",
  "retrieval-store-write-exposure",
  "ai-egress-exposure",
  "declared-influence-exposure",
] as const;

export type RemediationFactoryPriorityView = (typeof REMEDIATION_FACTORY_PRIORITY_VIEW_VALUES)[number];

export const REMEDIATION_FACTORY_PRIORITY_VIEW_PARAM = "priorityView" as const;

export function normalizeRemediationFactoryPriorityViewQuery(
  raw: string | null | undefined,
): RemediationFactoryPriorityView {
  const trimmed = raw?.trim() ?? "";

  if (trimmed === "ai-agent-exposure") {
    return "ai-agent-exposure";
  }

  if (trimmed === "retrieval-store-write-exposure") {
    return "retrieval-store-write-exposure";
  }

  if (trimmed === "ai-egress-exposure") {
    return "ai-egress-exposure";
  }

  if (trimmed === "declared-influence-exposure") {
    return "declared-influence-exposure";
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
    case "retrieval-store-write-exposure":
      return "Retrieval store write exposure";
    case "ai-egress-exposure":
      return "AI egress exposure";
    case "declared-influence-exposure":
      return "Declared influence exposure";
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
  row: Pick<
    RemediationPrioritizedFinding,
    "aiAgentExposure" | "aiRetrievalStoreWriteExposure" | "aiEgressExposure" | "aiDeclaredInfluenceExposure"
  >,
): boolean {
  if (view === "all") {
    return true;
  }

  if (view === "ai-agent-exposure") {
    return row.aiAgentExposure === true;
  }

  if (view === "retrieval-store-write-exposure") {
    return row.aiRetrievalStoreWriteExposure === true;
  }

  if (view === "ai-egress-exposure") {
    return row.aiEgressExposure === true;
  }

  return row.aiDeclaredInfluenceExposure === true;
}

export function computeRemediationFactoryPriorityViewCounts(
  rows: ReadonlyArray<
    Pick<
      RemediationPrioritizedFinding,
      "aiAgentExposure" | "aiRetrievalStoreWriteExposure" | "aiEgressExposure" | "aiDeclaredInfluenceExposure"
    >
  >,
): Readonly<Record<RemediationFactoryPriorityView, number>> {
  const aiAgentExposure = rows.filter((row) => row.aiAgentExposure === true).length;
  const retrievalStoreWriteExposure = rows.filter((row) => row.aiRetrievalStoreWriteExposure === true).length;
  const aiEgressExposure = rows.filter((row) => row.aiEgressExposure === true).length;
  const declaredInfluenceExposure = rows.filter((row) => row.aiDeclaredInfluenceExposure === true).length;

  return {
    all: rows.length,
    "ai-agent-exposure": aiAgentExposure,
    "retrieval-store-write-exposure": retrievalStoreWriteExposure,
    "ai-egress-exposure": aiEgressExposure,
    "declared-influence-exposure": declaredInfluenceExposure,
  };
}