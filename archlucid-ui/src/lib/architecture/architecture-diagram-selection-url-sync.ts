import type { ArchitectureDiagramElementKind } from "@/lib/architecture/architecture-diagram-provenance";
import type { ArchitectureDiagramModel } from "@/lib/architecture/architecture-diagram-types";
import type { ArchitectureDiagramSelectionUrlState } from "@/lib/architecture/architecture-diagram-selection-url";

export type ArchitectureDiagramSelectionSyncState = {
  readonly elementKind: ArchitectureDiagramElementKind | null;
  readonly elementId: string | null;
  readonly editorOpen: boolean;
};

function diagramSelectionElementExists(
  diagramModel: ArchitectureDiagramModel,
  elementKind: ArchitectureDiagramElementKind,
  elementId: string,
): boolean {
  if (elementKind === "node") {
    return diagramModel.nodes.some((node) => node.id === elementId && !node.removed);
  }

  return diagramModel.edges.some((edge) => edge.id === elementId && !edge.removed);
}

/** Map URL diagram selection params to panel selection state (including popstate clears). */
export function resolveArchitectureDiagramSelectionFromUrl(
  url: ArchitectureDiagramSelectionUrlState,
  diagramModel: ArchitectureDiagramModel | null,
): ArchitectureDiagramSelectionSyncState {
  const elementId = (url.elementId ?? "").trim();

  if (url.elementKind !== null && elementId.length > 0) {
    if (diagramModel === null) {
      return {
        elementKind: url.elementKind,
        elementId,
        editorOpen: false,
      };
    }

    if (diagramSelectionElementExists(diagramModel, url.elementKind, elementId)) {
      return {
        elementKind: url.elementKind,
        elementId,
        editorOpen: url.editorOpen,
      };
    }
  }

  return {
    elementKind: null,
    elementId: null,
    editorOpen: false,
  };
}