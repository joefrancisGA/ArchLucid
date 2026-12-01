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

  const first = collapsedPathIds[0]?.trim();

  if (first == null || first.length === 0) {
    return null;
  }

  return first;
}

export function remediationFactoryTopCutAdditionalPathIds(
  collapsedPathIds: ReadonlyArray<string>,
  highlightPathId: string | null,
): readonly string[] {
  if (highlightPathId == null) {
    return collapsedPathIds;
  }

  return collapsedPathIds.filter((pathId) => pathId.trim() !== highlightPathId);
}
