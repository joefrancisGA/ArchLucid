import {
  ARCHITECTURE_INVENTORY_SNAPSHOT_STALE_AFTER_MS,
} from "@/lib/architecture/architecture-inventory-snapshot-freshness";
import { formatCloudResourceExplorerWorkQueueLabel } from "@/lib/infra-evidence/infra-evidence-explorer-work-queue";
import type { CloudResourceExplorerWorkQueue } from "@/lib/infra-evidence/infra-evidence-explorer-work-queue";
import {
  formatInfraEvidenceSnapshotCapturedLabel,
  formatInfraEvidenceSubscriptionLabel,
} from "@/lib/infra-evidence/format-infra-evidence-snapshot-label";
import { formatRelativeTime } from "@/lib/relative-time";
import { parseIsoUtcMs } from "@/lib/format-iso-utc";
import type { EnterpriseStatusKind } from "@/lib/design-tokens";

export type InfraEvidenceAskScopeSummaryInput = {
  readonly cloudResourceId?: string;
  readonly snapshotId?: string;
  readonly snapshotCapturedUtc?: string | null;
  readonly snapshotSubscriptionName?: string | null;
  readonly snapshotSubscriptionId?: string | null;
  readonly diffId?: string;
  readonly findingId?: string;
  readonly instanceId?: string;
  readonly correspondenceId?: string;
  readonly assessmentId?: string;
  readonly auditEvidenceSnapshotId?: string;
  readonly controlId?: string;
  readonly workQueue?: CloudResourceExplorerWorkQueue;
  readonly securityEvidencePathId?: string;
};

export type InfraEvidenceAskSnapshotFreshness = {
  readonly snapshotId: string;
  readonly capturedLabel: string;
  readonly ageLabel: string;
  readonly statusKind: EnterpriseStatusKind;
  readonly statusLabel: string;
};

export function resolveInfraEvidenceAskSnapshotFreshness(
  snapshotId: string,
  snapshotCapturedUtc: string | null | undefined,
  nowMs: number = Date.now(),
): InfraEvidenceAskSnapshotFreshness | null {
  const trimmedSnapshotId = snapshotId.trim();

  if (trimmedSnapshotId.length === 0) {
    return null;
  }

  const capturedLabel = formatInfraEvidenceSnapshotCapturedLabel(snapshotCapturedUtc);
  const capturedMs = parseIsoUtcMs(snapshotCapturedUtc ?? "");
  const hasCaptureTime = !Number.isNaN(capturedMs);
  const ageLabel = hasCaptureTime ? formatRelativeTime(snapshotCapturedUtc ?? "", nowMs) : "Capture time was not stored.";
  const ageMs = nowMs - capturedMs;
  const future = hasCaptureTime && ageMs < 0;
  const stale = hasCaptureTime && ageMs >= ARCHITECTURE_INVENTORY_SNAPSHOT_STALE_AFTER_MS;
  const statusLabel = !hasCaptureTime
    ? "Snapshot freshness was not stored."
    : future
      ? "Future-dated snapshot"
      : stale
        ? "Stale snapshot"
        : "Current snapshot";

  return {
    snapshotId: trimmedSnapshotId,
    capturedLabel,
    ageLabel,
    statusKind: stale || future || !hasCaptureTime ? "needs-attention" : "ready",
    statusLabel,
  };
}

function formatSnapshotScopeSegment(
  snapshotId: string,
  snapshotCapturedUtc: string | null | undefined,
): string {
  const trimmedSnapshotId = snapshotId.trim();

  if (trimmedSnapshotId.length === 0) {
    return "";
  }

  const freshness = resolveInfraEvidenceAskSnapshotFreshness(trimmedSnapshotId, snapshotCapturedUtc);

  if (freshness == null) {
    return `snapshot ${trimmedSnapshotId}`;
  }

  const capturedSuffix =
    snapshotCapturedUtc != null && snapshotCapturedUtc.trim().length > 0
      ? ` (captured ${freshness.capturedLabel})`
      : " (captured time was not stored)";

  return `snapshot ${trimmedSnapshotId}${capturedSuffix}`;
}

export function formatInfraEvidenceAskScopeStack(input: InfraEvidenceAskScopeSummaryInput): string | null {
  const segments: string[] = [];

  if (input.cloudResourceId != null && input.cloudResourceId.trim().length > 0) {
    const resourceId = input.cloudResourceId.trim();
    segments.push(`Resource name was not stored. Resource id: ${resourceId}.`);
  }

  if (input.snapshotId != null && input.snapshotId.trim().length > 0) {
    segments.push(formatSnapshotScopeSegment(input.snapshotId, input.snapshotCapturedUtc));

    const subscriptionLabel = formatInfraEvidenceSubscriptionLabel(
      input.snapshotSubscriptionName,
      input.snapshotSubscriptionId,
    );

    segments.push(
      subscriptionLabel != null && subscriptionLabel.length > 0
        ? subscriptionLabel
        : "Subscription was not stored.",
    );
  }

  if (input.diffId != null && input.diffId.trim().length > 0) {
    segments.push(`drift diff ${input.diffId.trim()}`);
  }

  if (input.findingId != null && input.findingId.trim().length > 0) {
    segments.push(`finding ${input.findingId.trim()}`);
  }

  if (input.instanceId != null && input.instanceId.trim().length > 0) {
    segments.push(`remediation instance ${input.instanceId.trim()}`);
  }

  if (input.correspondenceId != null && input.correspondenceId.trim().length > 0) {
    segments.push(`diagram correspondence ${input.correspondenceId.trim()}`);
  }

  if (
    input.assessmentId != null
    && input.assessmentId.trim().length > 0
    && input.auditEvidenceSnapshotId != null
    && input.auditEvidenceSnapshotId.trim().length > 0
    && input.controlId != null
    && input.controlId.trim().length > 0
  ) {
    segments.push(`audit control ${input.controlId.trim()}`);
  }

  if (input.securityEvidencePathId != null && input.securityEvidencePathId.trim().length > 0) {
    segments.push(`stored security evidence path ${input.securityEvidencePathId.trim()}`);
  }

  if (input.workQueue != null && input.workQueue !== "all") {
    segments.push(`explorer ${formatCloudResourceExplorerWorkQueueLabel(input.workQueue)}`);
  }

  if (segments.length === 0) {
    return null;
  }

  return segments.join(" → ");
}

export const INFRA_EVIDENCE_ASK_SNAPSHOT_HONESTY_WITH_SNAPSHOT =
  "Answers use the inventory snapshot on this page. They do not query live Azure." as const;

export const INFRA_EVIDENCE_ASK_SNAPSHOT_HONESTY_WITHOUT_SNAPSHOT =
  "No inventory snapshot is on this page. Ask does not query live Azure." as const;

export function resolveInfraEvidenceAskSnapshotHonestyMessage(snapshotId: string | null | undefined): string {
  if (snapshotId === null || snapshotId === undefined || snapshotId.trim().length === 0) {
    return INFRA_EVIDENCE_ASK_SNAPSHOT_HONESTY_WITHOUT_SNAPSHOT;
  }

  return INFRA_EVIDENCE_ASK_SNAPSHOT_HONESTY_WITH_SNAPSHOT;
}
