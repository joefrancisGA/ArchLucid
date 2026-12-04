import type { components } from "@/lib/api-types/schemas.generated";

type ArchitectureDiagramModelRecord = components["schemas"]["ArchitectureDiagramModelRecord"];
type ArchitectureDiagramNodeRecord = components["schemas"]["ArchitectureDiagramNodeRecord"];
type ArchitectureDiagramEdgeRecord = components["schemas"]["ArchitectureDiagramEdgeRecord"];

export function filterVisionDiagramIngestModel(
  model: ArchitectureDiagramModelRecord,
  selectedNodeIds: ReadonlySet<string>,
): ArchitectureDiagramModelRecord {
  const nodes =
    model.nodes?.filter((node) => selectedNodeIds.has(node.id?.trim() ?? "")) ?? [];
  const allowedNodeIds = new Set(nodes.map((node) => node.id?.trim() ?? "").filter((id) => id.length > 0));
  const edges =
    model.edges?.filter((edge) => {
      const sourceId = edge.sourceId?.trim() ?? "";
      const targetId = edge.targetId?.trim() ?? "";

      return allowedNodeIds.has(sourceId) && allowedNodeIds.has(targetId);
    }) ?? [];

  return {
    ...model,
    extractionMethod: "VisionOptIn",
    nodes: nodes as ArchitectureDiagramNodeRecord[],
    edges: edges as ArchitectureDiagramEdgeRecord[],
  };
}