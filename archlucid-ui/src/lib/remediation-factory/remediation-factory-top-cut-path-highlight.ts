export function remediationFactoryTopCutPathHighlightPressed(
  highlightPathId: string,
  selectedPathId: string | null,
): boolean {
  const selected = selectedPathId?.trim() ?? "";

  if (selected.length === 0) {
    return false;
  }

  return highlightPathId.trim() === selected;
}

export function resolveRemediationFactoryTopCutHighlightPathId(
  collapsedPathIds: ReadonlyArray<string>,
  selectedPathId: string | null,
): string | null {
  const selected = selectedPathId?.trim() ?? "";

  if (selected.length > 0) {
    const match = collapsedPathIds.find((pathId) => pathId.trim() === selected);

    if (match !== undefined) {
      return match.trim();
    }
  }

  return firstNonEmptyCollapsedPathId(collapsedPathIds);
}

export function remediationFactoryTopCutAdditionalPathIds(
  collapsedPathIds: ReadonlyArray<string>,
  highlightPathId: string | null,
): readonly string[] {
  const trimmedHighlight = highlightPathId?.trim() ?? "";

  const candidates =
    trimmedHighlight.length === 0
      ? collapsedPathIds
      : collapsedPathIds.filter((pathId) => pathId.trim() !== trimmedHighlight);

  return normalizeCollapsedPathIdList(candidates);
}

function firstNonEmptyCollapsedPathId(collapsedPathIds: ReadonlyArray<string>): string | null {
  for (const pathId of collapsedPathIds) {
    const trimmed = pathId.trim();

    if (trimmed.length > 0) {
      return trimmed;
    }
  }

  return null;
}

function normalizeCollapsedPathIdList(collapsedPathIds: ReadonlyArray<string>): readonly string[] {
  const seen = new Set<string>();
  const normalized: string[] = [];

  for (const pathId of collapsedPathIds) {
    const trimmed = pathId.trim();

    if (trimmed.length === 0 || seen.has(trimmed)) {
      continue;
    }

    seen.add(trimmed);
    normalized.push(trimmed);
  }

  return normalized;
}
