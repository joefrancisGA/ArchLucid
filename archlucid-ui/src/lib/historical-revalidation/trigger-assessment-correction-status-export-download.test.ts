import { describe, expect, it, vi } from "vitest";

import { formatAssessmentCorrectionStatusExport } from "./format-assessment-correction-status";
import { triggerAssessmentCorrectionStatusExportDownload } from "./trigger-assessment-correction-status-export-download";
import type { AssessmentCorrectionStatusView } from "./assessment-correction-status-types";

const triggerBrowserBlobDownload = vi.fn(async () => undefined);

vi.mock("@/lib/api/downloads-blob-trigger-browser", () => ({
  triggerBrowserBlobDownload: (...args: unknown[]) => triggerBrowserBlobDownload(...args),
}));

describe("triggerAssessmentCorrectionStatusExportDownload", () => {
  const descriptorSha256 = "b".repeat(64);

  const originalSealedView: AssessmentCorrectionStatusView = {
    originalAssessmentId: "f0011000-0000-4000-8000-000000000010",
    authoritativeAssessmentId: null,
    state: "originalSealed",
    history: [],
  };

  it("downloads plain text that names Original sealed for FND-110 sealed pin", async () => {
    triggerBrowserBlobDownload.mockClear();

    await triggerAssessmentCorrectionStatusExportDownload(descriptorSha256, originalSealedView);

    expect(triggerBrowserBlobDownload).toHaveBeenCalledTimes(1);
    const [blob] = triggerBrowserBlobDownload.mock.calls[0] ?? [];
    expect(blob).toBeInstanceOf(Blob);
    const text = await (blob as Blob).text();

    expect(text).toBe(formatAssessmentCorrectionStatusExport(descriptorSha256, originalSealedView));
    expect(text).toContain("Original sealed assessment remains authoritative");
  });
});