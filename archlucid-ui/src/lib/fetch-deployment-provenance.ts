import { apiGetSealedManifestAware } from "@/lib/api/api-get-sealed-manifest-aware";

export type DeploymentProvenanceGraphSummary = {
  readonly declarationId: string;
  readonly sourceFormat: string;
  readonly nodeCount: number;
  readonly edgeCount: number;
  readonly lineageGapCount: number;
  readonly inventoryLinkCount: number;
  readonly fourRealityDriftCount: number;
};

export type DeploymentProvenanceSummary = {
  readonly contextSnapshotId: string;
  readonly advisoryTerraformInventorySnapshotId: string | null;
  readonly graphs: readonly DeploymentProvenanceGraphSummary[];
};

type DeploymentProvenanceResponseWire = {
  contextSnapshotId?: string;
  advisoryTerraformInventorySnapshotId?: string | null;
  graphs?: Array<{
    declarationId?: string;
    sourceFormat?: string;
    nodes?: unknown[];
    edges?: unknown[];
    lineageGaps?: string[];
  }>;
};

export async function fetchDeploymentProvenanceSummary(
  runId: string,
): Promise<DeploymentProvenanceSummary | null> {
  const trimmed = runId.trim();

  if (trimmed.length === 0) {
    return null;
  }

  const response = await apiGetSealedManifestAware<DeploymentProvenanceResponseWire>(
  `/v1/architecture/reviews/${encodeURIComponent(trimmed)}/deployment-provenance`,
  );

  if (response === null || !Array.isArray(response.graphs) || response.graphs.length === 0) {
    return null;
  }

  const graphs: DeploymentProvenanceGraphSummary[] = response.graphs.map((graph) => {
    const lineageGaps = Array.isArray(graph.lineageGaps) ? graph.lineageGaps : [];
    const nodes = Array.isArray(graph.nodes) ? graph.nodes : [];
    const edges = Array.isArray(graph.edges) ? graph.edges : [];

    return {
      declarationId: graph.declarationId?.trim() ?? "unknown-declaration",
      sourceFormat: graph.sourceFormat?.trim() ?? "unknown-format",
      nodeCount: nodes.length,
      edgeCount: edges.length,
      lineageGapCount: lineageGaps.length,
      inventoryLinkCount: edges.filter(
        (edge) =>
          typeof edge === "object"
          && edge !== null
          && (edge as { type?: string }).type === "linkedToInventory",
      ).length,
      fourRealityDriftCount: lineageGaps.filter((gap) =>
        typeof gap === "string" && gap.startsWith("four_reality_drift"),
      ).length,
    };
  });

  return {
    contextSnapshotId: response.contextSnapshotId?.trim() ?? "",
    advisoryTerraformInventorySnapshotId:
      typeof response.advisoryTerraformInventorySnapshotId === "string"
        ? response.advisoryTerraformInventorySnapshotId
        : null,
    graphs,
  };
}