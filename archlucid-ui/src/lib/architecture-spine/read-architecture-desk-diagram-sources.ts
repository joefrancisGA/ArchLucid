/**
 * AS-044 — diagram source rows for the architecture identity desk (latest review context snapshot).
 */

import {
  ARCHITECTURE_IDENTITY_DESK_DIAGRAM_SOURCES_ANALYZED_STATUS,
  ARCHITECTURE_IDENTITY_DESK_DIAGRAM_SOURCES_NOT_EXTRACTED_STATUS,
} from "@/lib/architecture/architecture-identity-desk-copy";
import {
  PIXEL_DIAGRAM_FILE_NAME_NOT_STORED,
  readPixelDiagramNotVerifiableSourcesFromContextSnapshot,
  type PixelDiagramNotVerifiableSource,
} from "@/lib/architecture-spine/read-pixel-diagram-not-verifiable-sources";

/** Matches <see cref="StructuredDiagramCanonicalSourceTypes.StructuredDiagram" /> on canonical objects. */
export const STRUCTURED_DIAGRAM_CANONICAL_SOURCE_TYPE = "StructuredDiagram";

export const STRUCTURED_DIAGRAM_SOURCE_ID_NOT_STORED = "Diagram source id was not stored." as const;

export const STRUCTURED_DIAGRAM_SOURCE_ID_STORED_EMPTY = "Diagram source id was stored empty." as const;

export type ArchitectureDeskDiagramSourceStatus = "analyzed" | "not-extracted";

export type ArchitectureDeskDiagramSourceRow = {
  readonly sourceKey: string;
  readonly label: string;
  readonly status: ArchitectureDeskDiagramSourceStatus;
  readonly nodeCount: number | null;
  /** Populated for pixel not-extracted rows so vision opt-in can target stored files (DAU-11). */
  readonly pixelSource?: PixelDiagramNotVerifiableSource | null;
};

type CanonicalObjectWire = {
  readonly sourceType?: string;
  readonly sourceId?: string;
};

export function formatArchitectureDeskDiagramSourceRow(row: ArchitectureDeskDiagramSourceRow): string {
  if (row.status === "not-extracted") {
    const countSuffix =
      row.nodeCount === null
        ? " Node count was not stored."
        : typeof row.nodeCount === "number" && Number.isFinite(row.nodeCount)
          ? ` (${row.nodeCount} node${row.nodeCount === 1 ? "" : "s"})`
          : "";

    return `${row.label} — ${ARCHITECTURE_IDENTITY_DESK_DIAGRAM_SOURCES_NOT_EXTRACTED_STATUS}${countSuffix}`;
  }

  if (row.nodeCount === null) {
    return `${row.label} — ${ARCHITECTURE_IDENTITY_DESK_DIAGRAM_SOURCES_ANALYZED_STATUS} Node count was not stored.`;
  }

  const nodeCount = row.nodeCount;
  const nodeClause = ` (${nodeCount} node${nodeCount === 1 ? "" : "s"})`;

  return `${row.label} — ${ARCHITECTURE_IDENTITY_DESK_DIAGRAM_SOURCES_ANALYZED_STATUS}${nodeClause}`;
}

function readStructuredDiagramSourceRows(contextSnapshot: Record<string, unknown>): ArchitectureDeskDiagramSourceRow[] {
  const canonicalObjects = contextSnapshot.canonicalObjects;

  if (!Array.isArray(canonicalObjects)) {
    return [];
  }

  const nodeCountBySourceId = new Map<string, number>();

  for (const item of canonicalObjects) {
    if (item === null || typeof item !== "object") {
      continue;
    }

    const wire = item as CanonicalObjectWire;
    const sourceType = wire.sourceType?.trim() ?? "";

    if (sourceType.localeCompare(STRUCTURED_DIAGRAM_CANONICAL_SOURCE_TYPE, undefined, { sensitivity: "accent" }) !== 0) {
      continue;
    }

    const sourceIdRaw = wire.sourceId;

    if (sourceIdRaw === null || sourceIdRaw === undefined) {
      nodeCountBySourceId.set(
        STRUCTURED_DIAGRAM_SOURCE_ID_NOT_STORED,
        (nodeCountBySourceId.get(STRUCTURED_DIAGRAM_SOURCE_ID_NOT_STORED) ?? 0) + 1,
      );
      continue;
    }

    if (sourceIdRaw.length === 0) {
      nodeCountBySourceId.set(
        STRUCTURED_DIAGRAM_SOURCE_ID_NOT_STORED,
        (nodeCountBySourceId.get(STRUCTURED_DIAGRAM_SOURCE_ID_NOT_STORED) ?? 0) + 1,
      );
      continue;
    }

    const sourceId = sourceIdRaw.trim();

    if (sourceId.length === 0) {
      nodeCountBySourceId.set(
        STRUCTURED_DIAGRAM_SOURCE_ID_STORED_EMPTY,
        (nodeCountBySourceId.get(STRUCTURED_DIAGRAM_SOURCE_ID_STORED_EMPTY) ?? 0) + 1,
      );
      continue;
    }

    nodeCountBySourceId.set(sourceId, (nodeCountBySourceId.get(sourceId) ?? 0) + 1);
  }

  return [...nodeCountBySourceId.entries()]
    .sort(([left], [right]) => left.localeCompare(right))
    .map(([sourceId, nodeCount]) => ({
      sourceKey: `structured:${sourceId}`,
      label: sourceId,
      status: "analyzed" as const,
      nodeCount,
    }));
}

const PIXEL_DIAGRAM_MISSING_FILE_NAME_SOURCE_KEY = "pixel:file-name-not-stored" as const;

function readPixelDiagramSourceRows(contextSnapshot: unknown): ArchitectureDeskDiagramSourceRow[] {
  const pixelSources = readPixelDiagramNotVerifiableSourcesFromContextSnapshot(contextSnapshot);
  const seenFileNames = new Set<string>();
  let sawMissingFileName = false;
  const rows: ArchitectureDeskDiagramSourceRow[] = [];

  for (const source of pixelSources) {
    if (source.fileName === null || source.fileName.trim().length === 0) {
      if (sawMissingFileName) {
        continue;
      }

      sawMissingFileName = true;
      rows.push({
        sourceKey: PIXEL_DIAGRAM_MISSING_FILE_NAME_SOURCE_KEY,
        label: PIXEL_DIAGRAM_FILE_NAME_NOT_STORED,
        status: "not-extracted",
        nodeCount: null,
        pixelSource: source,
      });
      continue;
    }

    const fileName = source.fileName.trim();

    if (seenFileNames.has(fileName)) {
      continue;
    }

    seenFileNames.add(fileName);
    rows.push({
      sourceKey: `pixel:${fileName}`,
      label: fileName,
      status: "not-extracted",
      nodeCount: null,
      pixelSource: source,
    });
  }

  return rows;
}

export function readArchitectureDeskDiagramSourcesFromContextSnapshot(
  contextSnapshot: unknown,
): readonly ArchitectureDeskDiagramSourceRow[] {
  if (contextSnapshot === null || contextSnapshot === undefined || typeof contextSnapshot !== "object") {
    return [];
  }

  const structuredRows = readStructuredDiagramSourceRows(contextSnapshot as Record<string, unknown>);
  const pixelRows = readPixelDiagramSourceRows(contextSnapshot);

  return [...structuredRows, ...pixelRows];
}
