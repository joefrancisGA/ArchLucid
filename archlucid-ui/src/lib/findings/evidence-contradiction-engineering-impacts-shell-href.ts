import { parseCoverageGapCaseIdFromImpactsPath } from "@/lib/findings/parse-coverage-gap-case-id-from-impacts-path";

export function evidenceContradictionEngineeringImpactsShellHref(
  impactsPath: string,
  context: {
    readonly runId: string;
    readonly snapshotId?: string | null;
    readonly findingId?: string | null;
  },
): string | null {
  const caseId = parseCoverageGapCaseIdFromImpactsPath(impactsPath);
  const runId = context.runId.trim();

  if (caseId === null || runId.length === 0) {
    return null;
  }

  const params = new URLSearchParams({ caseId, runId });
  const snapshotId = context.snapshotId?.trim() ?? "";
  const findingId = context.findingId?.trim() ?? "";

  if (snapshotId.length > 0) {
    params.set("snapshotId", snapshotId);
  }

  if (findingId.length > 0) {
    params.set("findingId", findingId);
  }

  return `/governance/infrastructure/engineering-coverage-impacts?${params.toString()}`;
}