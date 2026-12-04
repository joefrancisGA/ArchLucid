import type { ArchitectureDiagramPatch } from "@/lib/architecture/architecture-diagram-patch-types";

/** Accepted NL patches become asserted user edits — not open inferred suggestions. */
export function finalizeArchitectureDiagramPatchesForAccept(
  patches: readonly ArchitectureDiagramPatch[],
): ArchitectureDiagramPatch[] {
  return patches.map((patch) => {
    if (patch.kind === "add-node" || patch.kind === "add-edge") {
      return {
        ...patch,
        accepted: true,
        provenance: "asserted",
      };
    }

    return {
      ...patch,
      accepted: true,
    };
  });
}