import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import {
  formatWizardEvidenceAttachmentSummary,
  WizardEvidenceUploadZone,
} from "./WizardEvidenceUploadZone";

describe("formatWizardEvidenceAttachmentSummary", () => {
  it("returns empty copy when no files are attached", () => {
    expect(formatWizardEvidenceAttachmentSummary(0)).toBe("No files selected for upload yet.");
    expect(formatWizardEvidenceAttachmentSummary(0, "architecture context optional")).toBe(
      "No files selected for upload yet.",
    );
  });

  it("pluralizes file count and appends an optional suffix", () => {
    expect(formatWizardEvidenceAttachmentSummary(1)).toBe("1 file attached");
    expect(formatWizardEvidenceAttachmentSummary(2, "architecture context optional")).toBe(
      "2 files attached — architecture context optional",
    );
  });
});

describe("WizardEvidenceUploadZone", () => {
  it("reports the remaining files to the parent after removing an attachment", () => {
    const onFilesSelected = vi.fn();
    const diagram = new File(["diagram"], "network-topology.pdf", { type: "application/pdf" });
    const notes = new File(["notes"], "requirements.pdf", { type: "application/pdf" });
    render(<WizardEvidenceUploadZone onFilesSelected={onFilesSelected} />);

    fireEvent.change(screen.getByLabelText(/browse files/i, { selector: "input" }), {
      target: { files: [diagram, notes] },
    });
    expect(onFilesSelected).toHaveBeenLastCalledWith([diagram, notes]);

    fireEvent.click(screen.getByRole("button", { name: "Remove network-topology.pdf" }));

    expect(screen.queryByRole("button", { name: "Remove network-topology.pdf" })).not.toBeInTheDocument();
    expect(screen.getByTestId("wizard-evidence-upload-summary")).toHaveTextContent("1 file attached");
    expect(onFilesSelected).toHaveBeenCalledTimes(2);
    expect(onFilesSelected).toHaveBeenLastCalledWith([notes]);
  });

  it("bolds the Accepted label in the description helper", () => {
    render(
      <WizardEvidenceUploadZone description="Diagram, PDF export, or architecture document. Accepted: PDF, DOCX." />,
    );

    const acceptedLabel = screen.getByText("Accepted:");
    expect(acceptedLabel.tagName).toBe("SPAN");
    expect(acceptedLabel).toHaveClass("font-semibold");
  });

  it("shows inline attachment summary instead of a toast when files are selected", async () => {
    render(
      <WizardEvidenceUploadZone attachmentSummarySuffix="architecture context optional" />,
    );

    const input = screen.getByLabelText(/browse files/i, { selector: "input" });
    const file = new File(["diagram"], "network-topology.pdf", { type: "application/pdf" });

    fireEvent.change(input, { target: { files: [file] } });

    await waitFor(() => {
      expect(screen.getByTestId("wizard-evidence-upload-summary")).toHaveTextContent(
        "1 file attached — architecture context optional",
      );
    });
    expect(screen.getByTestId("wizard-evidence-upload-attachments")).toHaveTextContent(
      "network-topology.pdf",
    );
    expect(screen.getByRole("button", { name: "Remove network-topology.pdf" })).toBeInTheDocument();
  });
});
