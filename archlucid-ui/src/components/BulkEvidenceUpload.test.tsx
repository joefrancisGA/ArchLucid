import React from "react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { fireEvent, render, screen, waitFor } from "@testing-library/react";

import * as bulkEvidenceUploadClient from "@/lib/bulk-evidence-upload-client";
import { BULK_EVIDENCE_UPLOAD_MAX_FILES } from "@/lib/bulk-evidence-upload-copy";

import { BulkEvidenceUpload } from "./BulkEvidenceUpload";

vi.mock("@/lib/bulk-evidence-upload-client", () => ({
  postBulkEvidenceMultipartWithProgress: vi.fn(),
}));

const postBulkEvidence = vi.mocked(bulkEvidenceUploadClient.postBulkEvidenceMultipartWithProgress);

describe("BulkEvidenceUpload Component", () => {
  beforeEach(() => {
    postBulkEvidence.mockReset();
  });

  it("blocks upload when review id was not stored", () => {
    render(<BulkEvidenceUpload runId="   " />);

    expect(
      screen.getByText("Review id was not stored, so bulk evidence upload is not available."),
    ).toBeInTheDocument();
    expect(screen.getByRole("button", { name: /upload/i })).toBeDisabled();
  });

  it("renders quota indicator '0 / 200'", () => {
    render(<BulkEvidenceUpload runId="test-run-id" />);
    expect(screen.getByText(`0 / ${BULK_EVIDENCE_UPLOAD_MAX_FILES} files`)).toBeInTheDocument();
    expect(screen.getByText(/Upload up to 200 files per action/i)).toBeInTheDocument();
    expect(screen.getByText(/ZIP archives are expanded automatically/i)).toBeInTheDocument();
  });

  it("selecting 5 files shows '5 / 200'", () => {
    render(<BulkEvidenceUpload runId="test-run-id" />);

    const fileInput = screen.getByTestId("evidence-file-input");

    const files = Array.from({ length: 5 }).map((_, i) => new File(["content"], `file${i}.txt`, { type: "text/plain" }));
    fireEvent.change(fileInput, { target: { files } });

    expect(screen.getByText(`5 / ${BULK_EVIDENCE_UPLOAD_MAX_FILES} files`)).toBeInTheDocument();
  });

  it("selecting 201 files shows error and disables upload button", () => {
    render(<BulkEvidenceUpload runId="test-run-id" />);

    const fileInput = screen.getByTestId("evidence-file-input");

    const files = Array.from({ length: 201 }).map((_, i) => new File(["content"], `file${i}.txt`, { type: "text/plain" }));
    fireEvent.change(fileInput, { target: { files } });

    expect(
      screen.getByText(
        "Maximum 200 files per upload. Please remove 1 files or upload in multiple batches.",
      ),
    ).toBeInTheDocument();

    const uploadButton = screen.getByRole("button", { name: "Upload evidence" });
    expect(uploadButton).toBeDisabled();
  });

  it("removing a file updates count", () => {
    render(<BulkEvidenceUpload runId="test-run-id" />);

    const fileInput = screen.getByTestId("evidence-file-input");
    const file = new File(["content"], "test.txt", { type: "text/plain" });
    fireEvent.change(fileInput, { target: { files: [file] } });

    expect(screen.getByText("1 / 200 files")).toBeInTheDocument();

    const removeBtn = screen.getByRole("button", { name: "Remove test.txt" });
    fireEvent.click(removeBtn);

    expect(screen.getByText("0 / 200 files")).toBeInTheDocument();
  });

  it("shows upload progress and success summary", async () => {
    let finishUpload: ((value: { status: number; bodyText: string }) => void) | undefined;

    postBulkEvidence.mockImplementation((_runId, _files, onProgress) => {
      onProgress({ loadedBytes: 50, totalBytes: 100, percent: 50 });

      return new Promise((resolve) => {
        finishUpload = resolve;
      });
    });

    render(<BulkEvidenceUpload runId="test-run-id" />);

    const fileInput = screen.getByTestId("evidence-file-input");
    fireEvent.change(fileInput, {
      target: { files: [new File(["content"], "evidence.txt", { type: "text/plain" })] },
    });

    fireEvent.click(screen.getByRole("button", { name: "Upload evidence" }));

    expect(await screen.findByTestId("bulk-evidence-upload-progress")).toBeInTheDocument();
    expect(screen.getByText("50%")).toBeInTheDocument();
    expect(screen.getByTestId("bulk-evidence-upload-cancel")).toBeInTheDocument();

    finishUpload?.({
      status: 200,
      bodyText: JSON.stringify({ evidenceItemIds: ["id-1"] }),
    });

    await waitFor(() => {
      expect(screen.getByTestId("bulk-evidence-upload-summary")).toHaveTextContent("Evidence successfully uploaded");
    });
  });

  it("does not add files to an already-started upload batch", async () => {
    let finishUpload: ((result: { status: number; bodyText: string }) => void) | undefined;
    postBulkEvidence.mockImplementation(() => new Promise((resolve) => {
      finishUpload = resolve;
    }));
    render(<BulkEvidenceUpload runId="test-run-id" />);
    const input = screen.getByTestId("evidence-file-input");
    const first = new File(["first"], "first.txt");
    const late = new File(["late"], "late.txt");
    fireEvent.change(input, { target: { files: [first] } });
    fireEvent.click(screen.getByRole("button", { name: "Upload evidence" }));

    try {
      fireEvent.drop(screen.getByTestId("bulk-evidence-drop-zone"), { dataTransfer: { files: [late] } });
      fireEvent.change(input, { target: { files: [late] } });
      expect(screen.queryByText("late.txt")).not.toBeInTheDocument();
      expect(screen.getByRole("button", { name: "Select files" })).toBeDisabled();
      expect(screen.getByRole("button", { name: "Select folder" })).toBeDisabled();
      expect(postBulkEvidence).toHaveBeenCalledTimes(1);
      expect(postBulkEvidence.mock.calls[0]?.[1]).toEqual([first]);
    } finally {
      finishUpload?.({ status: 200, bodyText: JSON.stringify({ evidenceItemIds: ["stored-first"] }) });
      await screen.findByTestId("bulk-evidence-upload-summary");
    }

    fireEvent.change(input, { target: { files: [late] } });
    expect(screen.getByText("late.txt")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Upload evidence" })).toBeEnabled();
  });

  it("lists failed files after partial upload", async () => {
    postBulkEvidence.mockResolvedValue({
      status: 400,
      bodyText: JSON.stringify({
        detail: "An error occurred during upload. 1 of 2 files were uploaded. Error: storage",
      }),
    });

    render(<BulkEvidenceUpload runId="test-run-id" />);

    const fileInput = screen.getByTestId("evidence-file-input");
    fireEvent.change(fileInput, {
      target: {
        files: [
          new File(["a"], "first.txt", { type: "text/plain" }),
          new File(["b"], "second.txt", { type: "text/plain" }),
        ],
      },
    });

    fireEvent.click(screen.getByRole("button", { name: "Upload evidence" }));

    await waitFor(() => {
      expect(screen.getByTestId("bulk-evidence-upload-file-outcomes")).toHaveTextContent("second.txt");
    });
  });

  it("does not mark the later file uploaded when a ZIP produced multiple stored items", async () => {
    postBulkEvidence.mockResolvedValueOnce({
      status: 400,
      bodyText: JSON.stringify({
        detail: "An error occurred during upload. 2 of 2 files were uploaded. Error: storage",
        evidenceItemIds: ["zip-a", "zip-b"],
        fileOutcomes: [
          {
            fileIndex: 0, status: "uploaded",
            evidenceItems: [
              { evidenceItemId: "zip-a", fileName: "a.txt" },
              { evidenceItemId: "zip-b", fileName: "b.txt" },
            ],
          },
          { fileIndex: 1, status: "failed", evidenceItems: [] },
        ],
      }),
    });
    const onUploadSummary = vi.fn();
    render(<BulkEvidenceUpload runId="test-run-id" onUploadSummary={onUploadSummary} />);

    const archive = new File(["archive"], "archive.zip", { type: "application/zip" });
    const later = new File(["document"], "later.txt", { type: "text/plain" });
    fireEvent.change(screen.getByTestId("evidence-file-input"), { target: { files: [archive, later] } });
    fireEvent.click(screen.getByRole("button", { name: "Upload evidence" }));

    expect(await screen.findByTestId("bulk-evidence-upload-file-outcomes")).toHaveTextContent("later.txt");
    expect(onUploadSummary).toHaveBeenCalledWith(expect.objectContaining({ uploadedCount: 1, failedCount: 1 }));

    postBulkEvidence.mockResolvedValueOnce({ status: 200, bodyText: JSON.stringify({ evidenceItemIds: ["later"] }) });
    fireEvent.click(screen.getByRole("button", { name: "Upload evidence" }));
    expect(postBulkEvidence.mock.calls[1]?.[1]).toEqual([later]);
    await screen.findByText("Evidence successfully uploaded.");
  });

  it("enables retry after a failed upload when files remain selected", async () => {
    postBulkEvidence.mockResolvedValue({
      status: 500,
      bodyText: JSON.stringify({ detail: "Internal storage failure" }),
    });

    render(<BulkEvidenceUpload runId="test-run-id" />);

    const fileInput = screen.getByTestId("evidence-file-input");
    fireEvent.change(fileInput, {
      target: { files: [new File(["content"], "retry-me.txt", { type: "text/plain" })] },
    });

    fireEvent.click(screen.getByRole("button", { name: "Upload evidence" }));

    await waitFor(() => {
      expect(screen.getByTestId("operator-error-recovery-what-failed")).toBeInTheDocument();
    });

    expect(screen.getByTestId("bulk-evidence-upload-error-diagnostics")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Retry upload" })).toBeEnabled();
  });

  it("cancels an in-flight upload", async () => {
    let rejectUpload: ((error: DOMException) => void) | undefined;

    postBulkEvidence.mockImplementation((_runId, _files, _onProgress, signal) => {
      return new Promise((_resolve, reject) => {
        rejectUpload = reject;

        signal?.addEventListener("abort", () => {
          reject(new DOMException("Upload aborted", "AbortError"));
        });
      });
    });

    render(<BulkEvidenceUpload runId="test-run-id" />);

    const fileInput = screen.getByTestId("evidence-file-input");
    fireEvent.change(fileInput, {
      target: { files: [new File(["content"], "cancel-me.txt", { type: "text/plain" })] },
    });

    fireEvent.click(screen.getByRole("button", { name: "Upload evidence" }));

    await waitFor(() => {
      expect(screen.getByTestId("bulk-evidence-upload-cancel")).toBeInTheDocument();
    });

    fireEvent.click(screen.getByTestId("bulk-evidence-upload-cancel"));

    await waitFor(() => {
      expect(screen.getByText("Upload canceled.")).toBeInTheDocument();
    });

    expect(rejectUpload).toBeDefined();
    expect(screen.getByTestId("operator-error-recovery-next-step")).toHaveTextContent(/submitted evidence inventory/i);
  });

  it("does not expose a focusable drop-zone button", () => {
    render(<BulkEvidenceUpload runId="test-run-id" embedded />);

    expect(screen.getByTestId("bulk-evidence-drop-zone")).not.toHaveAttribute("role", "button");
    expect(screen.getByTestId("bulk-evidence-drop-zone")).not.toHaveAttribute("tabindex");
    expect(screen.getByText("Select files")).toBeInTheDocument();
    expect(screen.getByText("Select folder")).toBeInTheDocument();
    expect(screen.getByTestId("evidence-file-input")).toBeInTheDocument();
  });

  it("opens each hidden file picker from a focusable button", () => {
    render(<BulkEvidenceUpload runId="test-run-id" embedded />);
    const openFiles = vi.spyOn(screen.getByTestId("evidence-file-input"), "click");
    const openFolder = vi.spyOn(screen.getByTestId("evidence-folder-input"), "click");
    const filesButton = screen.getByRole("button", { name: "Select files" });
    const folderButton = screen.getByRole("button", { name: "Select folder" });

    filesButton.focus();
    expect(filesButton).toHaveFocus();
    fireEvent.click(filesButton, { detail: 0 });
    expect(openFiles).toHaveBeenCalledTimes(1);
    expect(openFolder).not.toHaveBeenCalled();

    folderButton.focus();
    expect(folderButton).toHaveFocus();
    fireEvent.click(folderButton, { detail: 0 });
    expect(openFolder).toHaveBeenCalledTimes(1);
  });

  it("shows full file names without title tooltips", () => {
    render(<BulkEvidenceUpload runId="test-run-id" />);

    const longName = "quarterly-architecture-brief-with-a-very-long-filename-for-wrapping.txt";
    const fileInput = screen.getByTestId("evidence-file-input");

    fireEvent.change(fileInput, {
      target: { files: [new File(["content"], longName, { type: "text/plain" })] },
    });

    const nameEl = screen.getByText(longName);

    expect(nameEl).toHaveClass("break-all");
    expect(nameEl).not.toHaveAttribute("title");
  });
});
