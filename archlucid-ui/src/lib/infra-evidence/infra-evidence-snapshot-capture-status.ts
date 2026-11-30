import type { EnterpriseStatusKind } from "@/lib/design-tokens";

export type InfraEvidenceSnapshotCaptureStatusPresentation = {
  readonly kind: EnterpriseStatusKind;
  readonly label:
    | "Ready"
    | "Needs attention"
    | "In progress"
    | "Blocked"
    | "Capture status was not stored"
    | "Capture status was stored empty"
    | "Capture status was not recognized";
  readonly description: string;
};

const READY: InfraEvidenceSnapshotCaptureStatusPresentation = {
  kind: "ready",
  label: "Ready",
  description: "Inventory capture completed.",
};

const PARTIAL: InfraEvidenceSnapshotCaptureStatusPresentation = {
  kind: "needs-attention",
  label: "Needs attention",
  description: "Inventory capture completed with gaps.",
};

const PENDING: InfraEvidenceSnapshotCaptureStatusPresentation = {
  kind: "in-progress",
  label: "In progress",
  description: "Inventory capture is still running.",
};

const FAILED: InfraEvidenceSnapshotCaptureStatusPresentation = {
  kind: "blocked",
  label: "Blocked",
  description: "Inventory capture failed.",
};

const UNRECOGNIZED: InfraEvidenceSnapshotCaptureStatusPresentation = {
  kind: "needs-attention",
  label: "Capture status was not recognized",
  description: "Inventory capture status is not recognized (not the same as a partial capture).",
};

const STORED_EMPTY: InfraEvidenceSnapshotCaptureStatusPresentation = {
  kind: "needs-attention",
  label: "Capture status was stored empty",
  description: "Inventory capture status was stored empty.",
};

const MISSING: InfraEvidenceSnapshotCaptureStatusPresentation = {
  kind: "needs-attention",
  label: "Capture status was not stored",
  description: "Inventory capture status was not stored.",
};

type CaptureLifecycle = "pending" | "succeeded" | "partial" | "failed";

/**
 * The snapshots API writes `AzureInventoryCaptureStatus` as a string
 * (`Pending`, `Succeeded`, `Partial`, `Failed`). Older fixtures still use the enum numbers.
 */
function parseCaptureLifecycle(captureStatus: number | string | null | undefined): CaptureLifecycle | null {
  if (typeof captureStatus === "number" && Number.isFinite(captureStatus)) {
    switch (captureStatus) {
      case 0:
        return "pending";
      case 1:
        return "succeeded";
      case 2:
        return "partial";
      case 3:
        return "failed";
      default:
        return null;
    }
  }

  if (typeof captureStatus !== "string") {
    return null;
  }

  switch (captureStatus.trim().toLowerCase()) {
    case "0":
    case "pending":
      return "pending";
    case "1":
    case "succeeded":
      return "succeeded";
    case "2":
    case "partial":
      return "partial";
    case "3":
    case "failed":
      return "failed";
    default:
      return null;
  }
}

/** True when capture lifecycle is still pending (resource census not finished). */
export function isInfraEvidenceSnapshotCapturePending(
  captureStatus: number | string | null | undefined,
): boolean {
  return parseCaptureLifecycle(captureStatus) === "pending";
}

/** True when capture lifecycle completed successfully (not partial, failed, or pending). */
export function isInfraEvidenceSnapshotCaptureSucceeded(
  captureStatus: number | string | null | undefined,
): boolean {
  return parseCaptureLifecycle(captureStatus) === "succeeded";
}

export function isInfraEvidenceSnapshotCapturePartial(
  captureStatus: number | string | null | undefined,
): boolean {
  return parseCaptureLifecycle(captureStatus) === "partial";
}

/** Maps Azure inventory capture lifecycle to canonical StatusTag presentation. */
export function resolveInfraEvidenceSnapshotCaptureStatusPresentation(
  captureStatus: number | string | null | undefined,
): InfraEvidenceSnapshotCaptureStatusPresentation {
  if (captureStatus == null) {
    return MISSING;
  }

  if (typeof captureStatus === "string" && captureStatus.length === 0) {
    return STORED_EMPTY;
  }

  if (typeof captureStatus === "string" && captureStatus.trim().length === 0) {
    return MISSING;
  }

  switch (parseCaptureLifecycle(captureStatus)) {
    case "succeeded":
      return READY;
    case "partial":
      return PARTIAL;
    case "pending":
      return PENDING;
    case "failed":
      return FAILED;
    default:
      return UNRECOGNIZED;
  }
}

/** Props for the inventory-snapshot capture `StatusTag`, including why the badge was chosen. */
export function infraEvidenceSnapshotCaptureStatusTagProps(
  captureStatus: number | string | null | undefined,
): {
  readonly kind: EnterpriseStatusKind;
  readonly label: InfraEvidenceSnapshotCaptureStatusPresentation["label"];
  readonly title: string;
  readonly "aria-label": string;
} {
  const presentation = resolveInfraEvidenceSnapshotCaptureStatusPresentation(captureStatus);

  return {
    kind: presentation.kind,
    label: presentation.label,
    title: presentation.description,
    "aria-label": `${presentation.label}. ${presentation.description}`,
  };
}
