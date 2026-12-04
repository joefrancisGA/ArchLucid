type CatalogTable = {
  readonly start: number;
  readonly end: number;
};

function catalogLines(markdown: string): string[] {
  return markdown.replace(/\r\n/g, "\n").split("\n");
}

function isTableRow(line: string): boolean {
  const trimmed = line.trim();

  return trimmed.startsWith("|") && trimmed.endsWith("|");
}

function isTableDivider(line: string): boolean {
  return /^\|\s*:?-{3,}:?\s*(?:\|\s*:?-{3,}:?\s*)+\|$/.test(line.trim());
}

/** The reference uses pipe-delimited tables with several different header vocabularies. */
function* catalogTables(lines: readonly string[]): Iterable<CatalogTable> {
  let inCodeFence = false;
  let i = 0;

  while (i < lines.length) {
    const line = lines[i] ?? "";

    if (line.trimStart().startsWith("```")) {
      inCodeFence = !inCodeFence;
      i++;
      continue;
    }

    if (inCodeFence || !isTableRow(line) || !isTableDivider(lines[i + 1] ?? "")) {
      i++;
      continue;
    }

    const start = i;
    i += 2;

    while (i < lines.length && isTableRow(lines[i] ?? "")) {
      i++;
    }

    yield { start, end: i };
  }
}

/** Counts data rows, excluding header rows and examples inside code fences. */
export function countConfigurationReferenceHelpCatalogKeys(markdown: string): number {
  let count = 0;

  for (const { start, end } of catalogTables(catalogLines(markdown))) {
    count += end - start - 2;
  }

  return count;
}

/** Filters catalog markdown table rows by a case-insensitive query. */
export function filterConfigurationReferenceHelpCatalogMarkdown(
  markdown: string,
  query: string,
): string {
  const normalizedQuery = query.trim().toLowerCase();

  if (normalizedQuery.length === 0) {
    return markdown;
  }

  const lines = catalogLines(markdown);
  const output: string[] = [];
  let cursor = 0;

  for (const { start, end } of catalogTables(lines)) {
    output.push(...lines.slice(cursor, start));
    const matches = lines.slice(start + 2, end).filter((line) =>
      line.toLowerCase().includes(normalizedQuery),
    );

    if (matches.length > 0) {
      output.push(...lines.slice(start, start + 2), ...matches);
    }

    cursor = end;
  }

  output.push(...lines.slice(cursor));

  return output.join("\n");
}
