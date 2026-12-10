import type { GovernanceFindingQueueRow } from "@/app/(operator)/governance/findings/governance-finding-queue-row";
import { isGovernanceFindingOpenRisk } from "@/lib/governance/governance-finding-open-risk";

export type ArchitectureRiskRegisterSummary = {
  readonly openRisks: number;
  readonly expiringExceptions: number;
  readonly pendingOwner: number;
  readonly overdueReview: number;
  readonly criticalFindings: number;
};

const WAIVER_EXPIRING_WINDOW_MS = 14 * 24 * 60 * 60 * 1000;

function isFindingRow(row: GovernanceFindingQueueRow): boolean {
  return row.recordKind === "finding";
}

export function hasExpiringRiskException(row: GovernanceFindingQueueRow, nowMs: number): boolean {
  const expiresRaw = row.waiverExpiresAtUtc?.trim() ?? "";

  if (expiresRaw.length === 0) {
    return false;
  }

  const expiresMs = Date.parse(expiresRaw);

  if (Number.isNaN(expiresMs)) {
    return false;
  }

  return expiresMs > nowMs && expiresMs <= nowMs + WAIVER_EXPIRING_WINDOW_MS;
}

function isOverdueReview(row: GovernanceFindingQueueRow, nowMs: number): boolean {
  const dueRaw = row.revisitDueUtc?.trim() ?? "";

  if (dueRaw.length === 0) {
    return false;
  }

  const dueMs = Date.parse(dueRaw);

  if (Number.isNaN(dueMs)) {
    return false;
  }

  return dueMs < nowMs;
}

function isOpenRisk(row: GovernanceFindingQueueRow): boolean {
  return isGovernanceFindingOpenRisk(row);
}

function hasPendingOwner(row: GovernanceFindingQueueRow): boolean {
  if (!isFindingRow(row)) {
    return false;
  }

  return (row.ownerUserId?.trim() ?? "").length === 0;
}

function isScopedViewCriticalFinding(row: GovernanceFindingQueueRow): boolean {
  if (!isFindingRow(row)) {
    return false;
  }

  const normalized = row.severity.trim().toLowerCase();

  return normalized === "critical" || normalized === "error";
}

export function computeArchitectureRiskRegisterSummary(
  rows: readonly GovernanceFindingQueueRow[],
  nowMs: number = Date.now(),
): ArchitectureRiskRegisterSummary {
  return {
    openRisks: rows.filter((row) => isOpenRisk(row)).length,
    expiringExceptions: rows.filter((row) => hasExpiringRiskException(row, nowMs)).length,
    pendingOwner: rows.filter((row) => hasPendingOwner(row)).length,
    overdueReview: rows.filter((row) => isOverdueReview(row, nowMs)).length,
    criticalFindings: rows.filter((row) => isScopedViewCriticalFinding(row)).length,
  };
}
