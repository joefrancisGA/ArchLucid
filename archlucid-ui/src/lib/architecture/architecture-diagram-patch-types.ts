import type { ArchitectureContentProvenance } from "@/lib/architecture/architecture-structured-content-types";
import type { ArchitectureDiagramNodeKind } from "@/lib/architecture/architecture-diagram-types";

export type ArchitectureDiagramPatchProvenance = ArchitectureContentProvenance;

export type ArchitectureDiagramPatchBase = {
  readonly provenance: ArchitectureDiagramPatchProvenance;
  readonly accepted: boolean;
};

export type ArchitectureDiagramAddNodePatch = ArchitectureDiagramPatchBase & {
  readonly kind: "add-node";
  readonly id: string;
  readonly label: string;
  readonly nodeKind: ArchitectureDiagramNodeKind;
};

export type ArchitectureDiagramRemoveNodePatch = ArchitectureDiagramPatchBase & {
  readonly kind: "remove-node";
  readonly id: string;
};

export type ArchitectureDiagramRelabelNodePatch = ArchitectureDiagramPatchBase & {
  readonly kind: "relabel-node";
  readonly id: string;
  readonly label: string;
};

export type ArchitectureDiagramAddEdgePatch = ArchitectureDiagramPatchBase & {
  readonly kind: "add-edge";
  readonly id: string;
  readonly sourceId: string;
  readonly targetId: string;
  readonly label: string;
};

export type ArchitectureDiagramRemoveEdgePatch = ArchitectureDiagramPatchBase & {
  readonly kind: "remove-edge";
  readonly id: string;
};

export type ArchitectureDiagramPatch =
  | ArchitectureDiagramAddNodePatch
  | ArchitectureDiagramRemoveNodePatch
  | ArchitectureDiagramRelabelNodePatch
  | ArchitectureDiagramAddEdgePatch
  | ArchitectureDiagramRemoveEdgePatch;