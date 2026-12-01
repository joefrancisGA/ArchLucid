import type { ArchitectureDiagramElementKind } from "@/lib/architecture/architecture-diagram-provenance";
import { buildOperatorHrefFromSearch } from "@/lib/operator/operator-url-href-from-search";

export const ARCHITECTURE_DIAGRAM_KIND_PARAM = "diagKind";
export const ARCHITECTURE_DIAGRAM_ID_PARAM = "diagId";
export const ARCHITECTURE_DIAGRAM_EDIT_PARAM = "diagEdit";

const ARCHITECTURE_DIAGRAM_KIND_IDS = new Set<string>(["node", "edge"]);

export type ArchitectureDiagramSelectionUrlState = {
  readonly elementKind: ArchitectureDiagramElementKind | null;
  readonly elementId: string | null;
  readonly editorOpen: boolean;
};

export function parseArchitectureDiagramKindFromSearch(
  raw: string | null | undefined,
): ArchitectureDiagramElementKind | null {
  if (raw === null || raw === undefined) {
    return null;
  }

  const trimmed = raw.trim().toLowerCase();

  if (!ARCHITECTURE_DIAGRAM_KIND_IDS.has(trimmed)) {
    return null;
  }

  return trimmed as ArchitectureDiagramElementKind;
}

export function parseArchitectureDiagramIdFromSearch(raw: string | null | undefined): string {
  if (raw === null || raw === undefined) {
    return "";
  }

  return raw.trim();
}

export function parseArchitectureDiagramEditOpenFromSearch(raw: string | null | undefined): boolean {
  if (raw === null || raw === undefined) {
    return false;
  }

  const trimmed = raw.trim().toLowerCase();

  return trimmed === "1" || trimmed === "true";
}


export function parseArchitectureDiagramSelectionFromSearch(search: string): ArchitectureDiagramSelectionUrlState {
  const params = new URLSearchParams(search);

  return {
    elementKind: parseArchitectureDiagramKindFromSearch(params.get(ARCHITECTURE_DIAGRAM_KIND_PARAM)),
    elementId: parseArchitectureDiagramIdFromSearch(params.get(ARCHITECTURE_DIAGRAM_ID_PARAM)),
    editorOpen: parseArchitectureDiagramEditOpenFromSearch(params.get(ARCHITECTURE_DIAGRAM_EDIT_PARAM)),
  };
}

export function architectureDiagramSelectionUrlNeedsCleanup(
  parsed: ArchitectureDiagramSelectionUrlState,
): boolean {
  const elementId = (parsed.elementId ?? "").trim();

  if (parsed.elementKind === null && elementId.length > 0) {
    return true;
  }

  if (parsed.elementKind !== null && elementId.length === 0) {
    return true;
  }

  if (parsed.editorOpen && (parsed.elementKind === null || elementId.length === 0)) {
    return true;
  }

  return false;
}

export function architectureDiagramSelectionHrefFromSearch(
  currentSearch: string,
  state: ArchitectureDiagramSelectionUrlState,
  pathname: string,
): string {
  return buildOperatorHrefFromSearch(currentSearch, pathname, {
    selectionSwitch: { kind: "disclosure-only" },
    mutate: (params) => {
    const elementId = (state.elementId ?? "").trim();

    if (state.elementKind === null || elementId.length === 0) {
      params.delete(ARCHITECTURE_DIAGRAM_KIND_PARAM);
      params.delete(ARCHITECTURE_DIAGRAM_ID_PARAM);
      params.delete(ARCHITECTURE_DIAGRAM_EDIT_PARAM);
    } else {
      params.set(ARCHITECTURE_DIAGRAM_KIND_PARAM, state.elementKind);
      params.set(ARCHITECTURE_DIAGRAM_ID_PARAM, elementId);

      if (!state.editorOpen) {
        params.delete(ARCHITECTURE_DIAGRAM_EDIT_PARAM);
      } else {
        params.set(ARCHITECTURE_DIAGRAM_EDIT_PARAM, "1");
      }
    }
    },
  });
}

function architectureDiagramSelectionPairFingerprint(
  state: ArchitectureDiagramSelectionUrlState,
): string | null {
  const elementId = (state.elementId ?? "").trim();

  if (state.elementKind === null || elementId.length === 0) {
    return null;
  }

  return `${state.elementKind}\0${elementId}\0${state.editorOpen}`;
}

/** Prefer committed-window diagram params when replaceState advanced ahead of useSearchParams. */
export function resolveArchitectureDiagramCommittedSearch(
  routerSearchKey: string,
  committedSearchKey: string,
): string {
  const routerTrimmed = routerSearchKey.trim();
  const committedTrimmed = committedSearchKey.trim();

  if (routerTrimmed.length === 0) {
    return committedTrimmed;
  }

  const routerParsed = parseArchitectureDiagramSelectionFromSearch(
    routerTrimmed.startsWith("?") ? routerTrimmed : `?${routerTrimmed}`,
  );
  const committedParsed = parseArchitectureDiagramSelectionFromSearch(
    committedTrimmed.startsWith("?") ? committedTrimmed : `?${committedTrimmed}`,
  );

  const committedFingerprint = architectureDiagramSelectionPairFingerprint(committedParsed);
  const routerFingerprint = architectureDiagramSelectionPairFingerprint(routerParsed);

  if (committedFingerprint !== null && committedFingerprint !== routerFingerprint) {
    return committedTrimmed;
  }

  return routerTrimmed;
}
