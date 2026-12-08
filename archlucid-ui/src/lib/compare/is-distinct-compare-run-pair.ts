import { canonicalizeDemoRunId } from "@/lib/demo-run-canonical";

/** True when both run ids are non-empty and not the same review after demo canonicalization. */
export function isDistinctCompareRunPair(leftRunId: string, rightRunId: string): boolean {
  const left = leftRunId.trim();
  const right = rightRunId.trim();

  if (left.length === 0 || right.length === 0) {
    return false;
  }

  return canonicalizeDemoRunId(left).toLowerCase() !== canonicalizeDemoRunId(right).toLowerCase();
}

/** True when both export-record ids are non-empty and not identical. */
export function isDistinctExportRecordComparePair(leftExportRecordId: string, rightExportRecordId: string): boolean {
  const left = leftExportRecordId.trim();
  const right = rightExportRecordId.trim();

  if (left.length === 0 || right.length === 0) {
    return false;
  }

  return left !== right;
}