export const FINDINGS_DENSE_TABLE_EMPTY_NOT_STORED_COPY =
  "No findings were stored on this review record." as const;

export function formatFindingsDenseTableEmptyCopy(input: {
  readonly visibleCount: number;
  readonly storedFindingsCount: number;
}): string {
  if (input.visibleCount > 0) {
    return FINDINGS_DENSE_TABLE_EMPTY_NOT_STORED_COPY;
  }

  if (input.storedFindingsCount > 0) {
    const noun = input.storedFindingsCount === 1 ? "finding is" : "findings are";

    return `No findings match the current filters. ${input.storedFindingsCount} stored ${noun} hidden — reset filters to view them.`;
  }

  return FINDINGS_DENSE_TABLE_EMPTY_NOT_STORED_COPY;
}