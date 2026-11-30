function countNoun(count: number, singular: string, plural: string): string {
  const noun = count === 1 ? singular : plural;

  return `${count} ${noun}`;
}

export function formatRemediationFactoryRankedPathsPaginationLine(
  page: number,
  rowCount: number,
  totalCount: number,
): string {
  const rows = countNoun(rowCount, "row", "rows");
  const paths = countNoun(totalCount, "ranked path", "ranked paths");

  return `Showing page ${page} (${rows}) of ${paths}.`;
}

export function formatRemediationFactoryRankedPathsScopeCount(
  page: number,
  rowCount: number,
  totalCount: number,
): string {
  const rows = countNoun(rowCount, "row", "rows");

  return `Showing page ${page} (${rows}) of ${totalCount}`;
}
