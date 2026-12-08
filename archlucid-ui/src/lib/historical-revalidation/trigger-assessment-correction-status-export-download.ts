import { triggerBrowserBlobDownload } from "@/lib/api/downloads-blob-trigger-browser";

import type { AssessmentCorrectionStatusView } from "./assessment-correction-status-types";
import { formatAssessmentCorrectionStatusExport } from "./format-assessment-correction-status";

export async function triggerAssessmentCorrectionStatusExportDownload(
  pinnedDescriptorSha256: string,
  view: AssessmentCorrectionStatusView,
): Promise<void> {
  const descriptor = pinnedDescriptorSha256.trim().toLowerCase();

  if (descriptor.length === 0) {
    return;
  }

  await triggerBrowserBlobDownload(
    new Blob([formatAssessmentCorrectionStatusExport(descriptor, view)], {
      type: "text/plain;charset=utf-8",
    }),
    "assessment-correction-status.txt",
  );
}