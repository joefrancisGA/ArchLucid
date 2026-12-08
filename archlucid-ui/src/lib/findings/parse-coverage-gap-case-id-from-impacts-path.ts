const IMPACTS_PATH =
  /^\/v1\/internal\/engineering\/coverage-gaps\/([0-9a-fA-F-]{36})\/impacts$/;

export function parseCoverageGapCaseIdFromImpactsPath(impactsPath: string): string | null {
  const trimmed = impactsPath.trim();
  const match = IMPACTS_PATH.exec(trimmed);

  if (match === null) {
    return null;
  }

  return match[1] ?? null;
}