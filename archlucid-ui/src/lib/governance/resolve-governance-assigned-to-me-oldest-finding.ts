import type { GovernanceFindingQueueRow } from "@/app/(operator)/governance/findings/governance-finding-queue-row";
import { resolveGovernanceQueueDueDateMs } from "@/lib/governance/governance-queue-due-date";

export type GovernanceAssignedToMeOldestFindingTarget = {
  readonly findingId: string;
  readonly findingTitle: string;
  readonly runId: string;
  readonly agingDays: number | null;
};

function compareAssignedToMeOldestFindings(
  left: GovernanceFindingQueueRow,
  right: GovernanceFindingQueueRow,
  compareAging: boolean,
): number {
  const leftAging = left.agingDays;
  const rightAging = right.agingDays;

  if (compareAging && typeof leftAging === "number" && typeof rightAging === "number") {
    const agingDelta = rightAging - leftAging;

    if (agingDelta !== 0) {
      return agingDelta;
    }
  }

  const leftDue = resolveGovernanceQueueDueDateMs(left);
  const rightDue = resolveGovernanceQueueDueDateMs(right);

  if (leftDue === null && rightDue === null) {
    return left.title.localeCompare(right.title);
  }

  if (leftDue === null) {
    return 1;
  }

  if (rightDue === null) {
    return -1;
  }

  const dueDelta = leftDue - rightDue;

  if (dueDelta !== 0) {
    return dueDelta;
  }

  return left.title.localeCompare(right.title);
}

/** Oldest assigned finding by aging days when complete, otherwise by soonest due date. */
export function resolveGovernanceAssignedToMeOldestFinding(
  rows: readonly GovernanceFindingQueueRow[],
): GovernanceAssignedToMeOldestFindingTarget | null {
  const findings = rows.filter((row) => row.recordKind === "finding");

  if (findings.length === 0) {
    return null;
  }

  // One ordering for the whole list prevents comparison cycles when some rows lack an age.
  const compareAging = findings.every((row) => typeof row.agingDays === "number" && Number.isFinite(row.agingDays));
  const sorted = findings.sort((left, right) => compareAssignedToMeOldestFindings(left, right, compareAging));
  const oldest = sorted[0];

  if (oldest === undefined) {
    return null;
  }

  return {
    findingId: oldest.findingId,
    findingTitle: oldest.title,
    runId: oldest.runId,
    agingDays: oldest.agingDays ?? null,
  };
}
