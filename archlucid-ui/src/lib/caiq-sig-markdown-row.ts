/** Split a questionnaire table row without changing field positions or escaped pipe syntax. */
export function splitCaiqSigMarkdownRow(row: string): string[] {
  const cells = row.trim().split(/(?<!\\)\|/);

  // Remove the framing delimiters only. Empty fields between them still occupy a column.
  if (cells[0] === "") {
    cells.shift();
  }

  if (cells[cells.length - 1] === "") {
    cells.pop();
  }

  return cells.map((cell) => cell.trim());
}
