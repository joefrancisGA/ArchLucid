import { describe, expect, it } from "vitest";

import {
  buildBulkEvidenceUploadSummary,
  bulkEvidenceRetryableFiles,
  mapBulkEvidenceFileOutcomes,
  parsePartialUploadCountFromDetail,
  resolveBulkEvidenceUploadSummary,
} from "./bulk-evidence-upload-outcome";
import { BULK_EVIDENCE_UPLOAD_EMPTY_FILE_REASON } from "@/lib/bulk-evidence-upload-copy";

describe("bulk-evidence-upload-outcome", () => {
  it("parses partial upload count from API detail", () => {
    expect(
      parsePartialUploadCountFromDetail("An error occurred during upload. 2 of 5 files were uploaded. Error: boom"),
    ).toBe(2);
    expect(parsePartialUploadCountFromDetail("Validation failed.")).toBeNull();
  });

  it("keeps an empty browser file name instead of substituting upload", () => {
    const file = new File(["x"], "", { type: "text/plain" });
    const outcomes = mapBulkEvidenceFileOutcomes([file], 1, "failed");

    expect(outcomes[0]?.fileName).toBe("");
  });

  it("maps sequential non-empty uploads and empty skips", () => {
    const files = [
      new File(["a"], "ok.txt"),
      new File([], "empty.txt"),
      new File(["b"], "late.txt"),
    ];

    const outcomes = mapBulkEvidenceFileOutcomes(files, 1, "Upload failed");

    expect(outcomes[0]?.status).toBe("uploaded");
    expect(outcomes[1]?.status).toBe("failed");
    expect(outcomes[1]?.reason).toBe(BULK_EVIDENCE_UPLOAD_EMPTY_FILE_REASON);
    expect(outcomes[2]?.status).toBe("failed");
    expect(outcomes[2]?.reason).toBe("Upload failed");
  });

  it("fills missing failure reasons with not-stored copy (P-14)", () => {
    const outcomes = mapBulkEvidenceFileOutcomes([new File(["a"], "a.txt")], 0, "   ");

    expect(outcomes[0]?.reason).toBe("Failure reason was not stored.");
  });

  it("builds partial summary when some files fail", () => {
    const files = [new File(["a"], "a.txt"), new File(["b"], "b.txt")];
    const summary = buildBulkEvidenceUploadSummary(files, 1, "Upload failed", "Done");

    expect(summary.isPartial).toBe(true);
    expect(summary.uploadedCount).toBe(1);
    expect(summary.failedCount).toBe(1);
    expect(summary.message).toContain("1 of 2");
  });
  it("keeps each archive entry on its original multipart input, even with duplicate filenames", () => {
    const files = [new File(["zip"], "same.zip"), new File(["text"], "same.zip")];
    const summary = resolveBulkEvidenceUploadSummary(files, 200, JSON.stringify({
      evidenceItemIds: ["first", "second", "plain"],
      fileOutcomes: [
        { fileIndex: 1, status: "uploaded", evidenceItems: [{ evidenceItemId: "plain", fileName: "same.zip" }] },
        { fileIndex: 0, status: "uploaded", evidenceItems: [
          { evidenceItemId: "first", fileName: "first.txt" },
          { evidenceItemId: "second", fileName: "second.txt" },
        ] },
      ],
    }))!;

    expect(summary.uploadedCount).toBe(2);
    expect(summary.failedCount).toBe(0);
    expect(summary.outcomes.map((row) => row.evidenceItems?.map((item) => item.evidenceItemId)))
      .toEqual([["first", "second"], ["plain"]]);
  });

  it("does not offer to retry a partially stored ZIP, but retains an input that was not attempted", () => {
    const empty = new File([], "empty.txt");
    const zip = new File(["archive"], "archive.zip");
    const waiting = new File(["text"], "waiting.txt");
    const files = [empty, zip, waiting];
    const summary = resolveBulkEvidenceUploadSummary(files, 400, JSON.stringify({
      fileOutcomes: [
        { fileIndex: 0, status: "skipped", evidenceItems: [] },
        { fileIndex: 1, status: "partial", evidenceItems: [{ evidenceItemId: "one", fileName: "one.txt" }] },
        { fileIndex: 2, status: "notAttempted", evidenceItems: [] },
      ],
    }))!;

    expect(summary.uploadedCount).toBe(0);
    expect(summary.isPartial).toBe(true);
    expect(summary.message).toContain("Some archive entries were stored");
    expect(summary.evidenceItemIds).toEqual(["one"]);
    expect(bulkEvidenceRetryableFiles(files, summary)).toEqual([waiting]);
  });

  it.each([
    [200, { evidenceItemIds: ["a", "b"] }],
    [400, { detail: "An error occurred during upload. 3 of 2 files were uploaded." }],
    [400, { detail: "An error occurred during upload. 2 of 2 files were uploaded.", fileOutcomes: [
      { fileIndex: 0, status: "uploaded", evidenceItems: [{ evidenceItemId: "a", fileName: "a.txt" }] },
      { fileIndex: 0, status: "failed", evidenceItems: [] },
    ] }],
  ] as const)("does not infer ZIP storage from an absent or invalid receipt (%s)", (status, body) => {
    const files = [new File(["zip"], "archive.zip"), new File(["text"], "later.txt")];
    const summary = resolveBulkEvidenceUploadSummary(files, status, JSON.stringify(body))!;

    expect(summary.uploadedCount).toBe(0);
    expect(summary.outcomes.map((outcome) => outcome.status)).toEqual(["unconfirmed", "unconfirmed"]);
    expect(bulkEvidenceRetryableFiles(files, summary)).toEqual([]);
  });

});
