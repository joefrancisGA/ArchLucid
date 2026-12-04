import type { ApiProblemDetails } from "@/lib/api-problem";
import { tryParseApiProblemDetails } from "@/lib/api-problem";
import { formatApiFailureMessage } from "@/lib/api-error";
import type { CloudInventoryPlatform } from "@/lib/cloud-inventory-platform";
import { uploadTier1InventoryPackage } from "@/lib/upload-tier1-inventory-package";
import { postBulkEvidenceMultipartWithProgress } from "@/lib/bulk-evidence-upload-client";
import {
  bulkEvidenceRetryableFiles,
  resolveBulkEvidenceUploadSummary,
} from "@/lib/bulk-evidence-upload-outcome";

export const WIZARD_PENDING_EVIDENCE_UPLOAD_DEFERRED_MESSAGE =
  "Review started, but not every evidence file was confirmed. Check the Evidence tab before retrying any missing files.";

export type WizardPendingEvidenceUploadResult =
  | { ok: true }
  | {
      ok: false;
      message: string;
      problem: ApiProblemDetails | null;
      correlationId: string | null;
      /** When present, only these confirmed unstored input files may be retried here. */
      retryableFiles?: readonly File[];
    };

function resolveUploadFailureMessage(status: number, bodyText: string): string {
  const problem = tryParseApiProblemDetails(bodyText, "application/problem+json");

  return formatApiFailureMessage(problem, status, "", bodyText);
}

export async function uploadWizardPendingInventoryEvidence(
  runId: string,
  platform: CloudInventoryPlatform,
  file: File,
  options?: { readonly onUploadProgress?: (percent: number) => void },
): Promise<WizardPendingEvidenceUploadResult> {
  const result = await uploadTier1InventoryPackage(platform, file, {
    runId,
    onUploadProgress: options?.onUploadProgress,
  });

  if (result.ok) {
    return { ok: true };
  }

  return {
    ok: false,
    message: result.message,
    problem: result.problem,
    correlationId: result.correlationId,
  };
}

/** @deprecated Prefer {@link uploadWizardPendingInventoryEvidence} with an explicit platform. */
export async function uploadWizardPendingAzureEvidence(
  runId: string,
  file: File,
  options?: { readonly onUploadProgress?: (percent: number) => void },
): Promise<WizardPendingEvidenceUploadResult> {
  return uploadWizardPendingInventoryEvidence(runId, "azure", file, options);
}

export async function uploadWizardPendingDocumentEvidence(
  runId: string,
  files: File[],
): Promise<WizardPendingEvidenceUploadResult> {
  if (files.length === 0) {
    return { ok: true };
  }

  try {
    const result = await postBulkEvidenceMultipartWithProgress(runId, files, () => {
      /* wizard track step does not surface per-file progress yet */
    });

    const summary = resolveBulkEvidenceUploadSummary(files, result.status, result.bodyText);
    if (summary !== null) {
      if (result.status >= 200 && result.status < 300 && summary.failedCount === 0) {
        return { ok: true };
      }

      return {
        ok: false,
        message: summary.message,
        problem: null,
        correlationId: null,
        retryableFiles: bulkEvidenceRetryableFiles(files, summary),
      };
    }

    return {
      ok: false,
      message: resolveUploadFailureMessage(result.status, result.bodyText),
      problem: tryParseApiProblemDetails(result.bodyText, "application/problem+json"),
      correlationId: null,
    };
  } catch {
    return {
      ok: false,
      message: "Document evidence upload failed.",
      problem: null,
      correlationId: null,
    };
  }
}
