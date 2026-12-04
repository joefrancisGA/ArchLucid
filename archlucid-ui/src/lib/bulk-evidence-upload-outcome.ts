import {
  BULK_EVIDENCE_UPLOAD_EMPTY_FILE_REASON,
  BULK_EVIDENCE_UPLOAD_FILE_NOT_STORED_REASON,
} from "@/lib/bulk-evidence-upload-copy";

export const BULK_EVIDENCE_FAILURE_REASON_NOT_STORED = "Failure reason was not stored." as const;

type BulkEvidenceInputStatus = "uploaded" | "partial" | "failed" | "skipped" | "notAttempted";

type BulkEvidenceStoredItem = {
  evidenceItemId: string;
  fileName: string;
};

/** Per-file row after a bulk evidence upload attempt. */
export type BulkEvidenceFileOutcome = {
  fileName: string;
  status: BulkEvidenceInputStatus | "unconfirmed";
  reason?: string;
  /** Catalog-confirmed entries for this input, present on structured receipts. */
  evidenceItems?: readonly BulkEvidenceStoredItem[];
};

export type BulkEvidenceUploadSummary = {
  uploadedCount: number;
  /** Submitted files that were not confirmed fully uploaded. */
  failedCount: number;
  outcomes: BulkEvidenceFileOutcome[];
  evidenceItemIds: readonly string[];
  /** True when some evidence was stored and one or more submitted files did not fully upload. */
  isPartial: boolean;
  /** Top-level operator message. */
  message: string;
};

export type BulkEvidenceUploadSuccessBody = {
  evidenceItemIds?: string[];
};

export function resolveBulkEvidenceFailureReason(reason: string | undefined): string {
  const trimmed = reason?.trim() ?? "";

  return trimmed.length > 0 ? trimmed : BULK_EVIDENCE_FAILURE_REASON_NOT_STORED;
}

/** Compatibility fallback for pre-receipt plain-file failure responses. */
export function parsePartialUploadCountFromDetail(detail: string | undefined): number | null {
  if (detail === undefined || detail.trim().length === 0) {
    return null;
  }

  const match = detail.match(/(\d+)\s+of\s+(\d+)\s+files were uploaded/i);

  if (match === null) {
    return null;
  }

  const uploaded = Number.parseInt(match[1] ?? "", 10);

  const expected = Number.parseInt(match[2] ?? "", 10);

  if (!Number.isSafeInteger(uploaded) || !Number.isSafeInteger(expected) || uploaded > expected) {
    return null;
  }

  return uploaded;
}

/**
 * Maps a legacy plain-file batch in input order. Never pass ZIP batches to this count-based fallback.
 */
export function mapBulkEvidenceFileOutcomes(
  files: File[],
  uploadedNonEmptyCount: number,
  failedReason: string,
): BulkEvidenceFileOutcome[] {
  let nonEmptyIndex = 0;

  return files.map((file) => {
    const fileName = file.name;

    if (file.size === 0) {
      return {
        fileName,
        status: "failed",
        reason: BULK_EVIDENCE_UPLOAD_EMPTY_FILE_REASON,
      };
    }

    nonEmptyIndex += 1;

    if (nonEmptyIndex <= uploadedNonEmptyCount) {
      return { fileName, status: "uploaded" };
    }

    return {
      fileName,
      status: "failed",
      reason: resolveBulkEvidenceFailureReason(failedReason),
    };
  });
}

export function buildBulkEvidenceUploadSummary(
  files: File[],
  uploadedNonEmptyCount: number,
  failedReason: string,
  successMessage: string,
  evidenceItemIds: readonly string[] = [],
): BulkEvidenceUploadSummary {
  const outcomes = mapBulkEvidenceFileOutcomes(files, uploadedNonEmptyCount, failedReason);
  const uploadedCount = outcomes.filter((o) => o.status === "uploaded").length;
  const failedCount = outcomes.filter((o) => o.status === "failed").length;
  const isPartial = uploadedCount > 0 && failedCount > 0;

  let message = successMessage;

  if (isPartial) {
    message = `${uploadedCount} of ${files.length} file(s) uploaded. ${failedCount} failed — see details below.`;
  }

  return {
    uploadedCount,
    failedCount,
    outcomes,
    evidenceItemIds,
    isPartial,
    message,
  };
}

export function parseEvidenceItemIdsFromSuccessBody(bodyText: string): readonly string[] {
  try {
    const parsed = JSON.parse(bodyText) as BulkEvidenceUploadSuccessBody;

    if (!Array.isArray(parsed.evidenceItemIds)) {
      return [];
    }

    return parsed.evidenceItemIds.filter((id): id is string => typeof id === "string" && id.trim().length > 0);
  } catch {
    return [];
  }
}

const LEGACY_RECEIPT_UNCONFIRMED =
  "The server did not confirm which files were stored. Check the evidence inventory before uploading again.";
const PARTIAL_ARCHIVE_REASON =
  "Some archive entries were stored. Check the evidence inventory and upload only missing files.";
const SKIPPED_ARCHIVE_REASON = "No eligible files were stored from this archive.";
const FAILED_FILE_REASON = "This file could not be stored.";

function isRecord(value: unknown): value is Record<string, unknown> {
  return value !== null && typeof value === "object" && !Array.isArray(value);
}

function readReceiptStatus(value: unknown): BulkEvidenceInputStatus | null {
  switch (value) {
    case "uploaded":
    case "partial":
    case "failed":
    case "skipped":
    case "notAttempted":
      return value;
    default:
      return null;
  }
}

function readReceiptItems(value: unknown, receivedIds: Set<string>): BulkEvidenceStoredItem[] | null {
  if (!Array.isArray(value)) {
    return null;
  }

  const items: BulkEvidenceStoredItem[] = [];
  for (const item of value) {
    if (!isRecord(item) || typeof item.evidenceItemId !== "string" || !item.evidenceItemId.trim()
      || typeof item.fileName !== "string" || !item.fileName.trim() || receivedIds.has(item.evidenceItemId)) {
      return null;
    }
    receivedIds.add(item.evidenceItemId);
    items.push({ evidenceItemId: item.evidenceItemId, fileName: item.fileName });
  }
  return items;
}

function readFileOutcomes(value: unknown, files: readonly File[]): BulkEvidenceFileOutcome[] | null {
  if (!Array.isArray(value) || value.length !== files.length) {
    return null;
  }

  const byInput = new Map<number, BulkEvidenceFileOutcome>();
  const receivedIds = new Set<string>();
  for (const row of value) {
    if (!isRecord(row) || typeof row.fileIndex !== "number" || !Number.isInteger(row.fileIndex)
      || row.fileIndex < 0 || row.fileIndex >= files.length || byInput.has(row.fileIndex)) {
      return null;
    }

    const status = readReceiptStatus(row.status);
    const evidenceItems = readReceiptItems(row.evidenceItems, receivedIds);
    if (status === null || evidenceItems === null
      || ((status === "uploaded" || status === "partial") !== (evidenceItems.length > 0))) {
      return null;
    }

    const file = files[row.fileIndex];
    const reason = status === "uploaded" ? undefined
      : status === "partial" ? PARTIAL_ARCHIVE_REASON
      : status === "skipped" ? (file.size === 0 ? BULK_EVIDENCE_UPLOAD_EMPTY_FILE_REASON : SKIPPED_ARCHIVE_REASON)
      : status === "notAttempted" ? BULK_EVIDENCE_UPLOAD_FILE_NOT_STORED_REASON
      : FAILED_FILE_REASON;
    byInput.set(row.fileIndex, { fileName: file.name, status, reason, evidenceItems });
  }

  return files.map((_file, index) => byInput.get(index)!);
}

function summarizeReceipt(outcomes: BulkEvidenceFileOutcome[]): BulkEvidenceUploadSummary {
  const uploadedCount = outcomes.filter((row) => row.status === "uploaded").length;
  const failedCount = outcomes.length - uploadedCount;
  const evidenceItemIds = outcomes.flatMap((row) => row.evidenceItems?.map((item) => item.evidenceItemId) ?? []);
  const needsArchiveReview = outcomes.some((row) => row.status === "partial");
  const hasUnconfirmed = outcomes.some((row) => row.status === "unconfirmed");
  const message = hasUnconfirmed ? LEGACY_RECEIPT_UNCONFIRMED
    : failedCount === 0 ? "Evidence successfully uploaded."
    : needsArchiveReview ? PARTIAL_ARCHIVE_REASON
    : uploadedCount === 0 ? "No evidence files were stored. See the file outcomes below."
    : `${uploadedCount} of ${outcomes.length} file(s) uploaded. ${failedCount} not fully uploaded — see details below.`;

  return { uploadedCount, failedCount, outcomes, evidenceItemIds, isPartial: evidenceItemIds.length > 0 && failedCount > 0, message };
}

function unconfirmedFileOutcomes(files: readonly File[]): BulkEvidenceFileOutcome[] {
  return files.map((file) => file.size === 0
    ? { fileName: file.name, status: "skipped", reason: BULK_EVIDENCE_UPLOAD_EMPTY_FILE_REASON }
    : { fileName: file.name, status: "unconfirmed", reason: "Storage was not confirmed for this file." });
}

/** Both upload entry points use the input-index receipt, never the number of expanded items. */
export function resolveBulkEvidenceUploadSummary(
  files: File[], status: number, bodyText: string,
): BulkEvidenceUploadSummary | null {
  let body: unknown;
  try {
    body = JSON.parse(bodyText);
  } catch {
    body = null;
  }

  if (isRecord(body) && "fileOutcomes" in body) {
    return summarizeReceipt(readFileOutcomes(body.fileOutcomes, files) ?? unconfirmedFileOutcomes(files));
  }

  const successful = status >= 200 && status < 300;
  const rawDetail = isRecord(body) && typeof body.detail === "string" ? body.detail : undefined;
  const zipPossible = files.some((file) => /\.zip$/i.test(file.name)
    || ["application/zip", "application/x-zip-compressed"].includes(file.type.toLowerCase()));
  // The legacy error may even report more stored items than submitted files.
  if (zipPossible && (successful || /of\s+\d+\s+files were uploaded/i.test(rawDetail ?? ""))) {
    return summarizeReceipt(unconfirmedFileOutcomes(files));
  }

  const partialUploaded = parsePartialUploadCountFromDetail(rawDetail);
  if (!successful && (partialUploaded === null || partialUploaded === 0)) {
    return null;
  }

  const evidenceItemIds = successful ? parseEvidenceItemIdsFromSuccessBody(bodyText) : [];
  const expected = files.filter((file) => file.size > 0).length;
  const uploaded = successful ? evidenceItemIds.length : (partialUploaded ?? 0);
  if (uploaded > expected || (successful && uploaded === 0 && expected > 0)) {
    return summarizeReceipt(unconfirmedFileOutcomes(files));
  }

  return buildBulkEvidenceUploadSummary(
    files, uploaded,
    successful ? BULK_EVIDENCE_UPLOAD_FILE_NOT_STORED_REASON : FAILED_FILE_REASON,
    successful && uploaded === expected ? "Evidence successfully uploaded." : "Upload completed with warnings.",
    evidenceItemIds,
  );
}

/** Never offer an automatic retry of a partly stored archive or an unconfirmed input. */
export function bulkEvidenceRetryableFiles(files: File[], summary: BulkEvidenceUploadSummary): File[] {
  return files.filter((file, index) => file.size > 0
    && (summary.outcomes[index]?.status === "failed" || summary.outcomes[index]?.status === "notAttempted"));
}
