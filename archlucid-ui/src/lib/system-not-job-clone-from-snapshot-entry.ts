import { CHEAP_EXPLORATION_SKETCH_A_CHANGE_DESK_CTA_LABEL } from "@/lib/cheap-exploration-adr-inventory";
import {
  labelForWorkingCareerRehearsalDoor,
  type WorkingCareerRehearsalDoorId,
} from "@/lib/governance/working-career-rehearsal-door";
import { BILLING_ARCHITECTURE_PACKAGE_OVERAGE_UNIT_LABEL } from "@/lib/vocabulary/billing-meter-vocabulary";

/** Relative to repository root (parent of archlucid-ui). */
export const SYSTEM_NOT_JOB_CLONE_FROM_SNAPSHOT_DOC_ANCHOR =
  "docs/architecture/adrs/0092-working-cheap-what-if-envelope.md" as const;

/** SN-008 / CE-001 desk CTA after spawn — architecture sketch path (ADR 0092). */
export const SYSTEM_NOT_JOB_CLONE_FROM_SNAPSHOT_DESK_CTA_LABEL =
  CHEAP_EXPLORATION_SKETCH_A_CHANGE_DESK_CTA_LABEL;

export const SYSTEM_NOT_JOB_CLONE_FROM_SNAPSHOT_CONFIRM_TITLE =
  "Start new version from snapshot?" as const;

export const SYSTEM_NOT_JOB_CLONE_FROM_SNAPSHOT_CONFIRM_ACTION = "Start new version" as const;

export const SYSTEM_NOT_JOB_CLONE_FROM_SNAPSHOT_CONFIRM_CANCEL_ACTION = "Cancel" as const;

export const SYSTEM_NOT_JOB_CLONE_FROM_SNAPSHOT_CONFIRM_DOOR_PENDING_DESCRIPTION =
  "Resolving rehearsal door inheritance before this confirmation copy finalizes." as const;

/** Command palette + work-action bridge discovery for spawn-locked clone CTAs. */
export const SYSTEM_NOT_JOB_CLONE_FROM_SNAPSHOT_SPAWN_LOCK_DOM_TEST_ID =
  "architecture-spawn-lock-clone-snapshot" as const;

export type SystemNotJobCloneFromSnapshotConfirmCopy = {
  readonly title: string;
  readonly description: string;
  readonly confirmLabel: string;
  readonly cancelLabel: string;
};

/** Full-run cost sentence when branch quota is unavailable (fallback only — SN-009 cap chrome preferred). */
export function resolveSystemNotJobCloneFromSnapshotFullRunCostSentence(): string {
  return `Submitting a full Record review later counts as one billable ${BILLING_ARCHITECTURE_PACKAGE_OVERAGE_UNIT_LABEL} (full pipeline run).`;
}

/**
 * SN-008 confirm copy: Rehearsal-stamped architecture sketch (ADR 0092), inherits CG door rules.
 * R12 branch cap honesty is rendered by SN-009 cost-cap chrome in the confirm dialog.
 */
export function resolveSystemNotJobCloneFromSnapshotConfirmCopy(args: {
  readonly effectiveDoor: WorkingCareerRehearsalDoorId;
}): SystemNotJobCloneFromSnapshotConfirmCopy {
  const doorLabel = labelForWorkingCareerRehearsalDoor(args.effectiveDoor);

  const description = [
    "Creates a new editable architecture draft under this architecture — the legal new version after spawn lock. The parent snapshot and linked review stay sealed.",
    `The clone stays ${doorLabel}-stamped as an architecture sketch (ADR 0092) until you explicitly execute a Record review. CG door rules apply to the new architecture draft.`,
    "Review the what-if branch cap below before you continue — a later full-pipeline submit is billable under R12.",
  ].join(" ");

  return {
    title: SYSTEM_NOT_JOB_CLONE_FROM_SNAPSHOT_CONFIRM_TITLE,
    description,
    confirmLabel: SYSTEM_NOT_JOB_CLONE_FROM_SNAPSHOT_CONFIRM_ACTION,
    cancelLabel: SYSTEM_NOT_JOB_CLONE_FROM_SNAPSHOT_CONFIRM_CANCEL_ACTION,
  };
}
