import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";

import { ArtifactIntegrityTechnicalDetails } from "./ArtifactIntegrityTechnicalDetails";
import { showError, showSuccess } from "@/lib/toast";
import type { ArtifactDescriptor } from "@/types/authority";

vi.mock("@/lib/toast", () => ({ showError: vi.fn(), showSuccess: vi.fn() }));

const sample: ArtifactDescriptor = {
  artifactId: "artifact-1",
  artifactType: "mermaid",
  name: "diagram.mmd",
  format: "text/plain",
  createdUtc: "2026-12-03T00:00:00Z",
  contentHash: "abcdef0123",
};

describe("ArtifactIntegrityTechnicalDetails clipboard feedback", () => {
  const originalClipboard = Object.getOwnPropertyDescriptor(window.navigator, "clipboard");

  afterEach(() => {
    if (originalClipboard !== undefined) {
      Object.defineProperty(window.navigator, "clipboard", originalClipboard);
    } else {
      Reflect.deleteProperty(window.navigator, "clipboard");
    }
    vi.clearAllMocks();
  });

  function renderCopyButton() {
    render(<ArtifactIntegrityTechnicalDetails artifacts={[sample]} />);
    const disclosure = screen.getByTestId("artifact-integrity-technical-details");
    disclosure.setAttribute("open", "");
    fireEvent.click(screen.getByRole("button", { name: "Copy all fingerprints" }));
  }

  it("reports a denied clipboard write without confirming success", async () => {
    const writeText = vi.fn().mockRejectedValue(new Error("Permission denied"));
    Object.defineProperty(window.navigator, "clipboard", { configurable: true, value: { writeText } });

    renderCopyButton();

    await waitFor(() => expect(showError).toHaveBeenCalledWith(
      "Could not copy integrity fingerprints",
      expect.stringContaining("Select"),
    ));
    expect(showSuccess).not.toHaveBeenCalled();
  });

  it("confirms success after copying the unmodified fingerprint", async () => {
    const writeText = vi.fn().mockResolvedValue(undefined);
    Object.defineProperty(window.navigator, "clipboard", { configurable: true, value: { writeText } });

    renderCopyButton();

    expect(writeText).toHaveBeenCalledWith(expect.stringMatching(/\tSHA-256\tabcdef0123$/));
    await waitFor(() => expect(showSuccess).toHaveBeenCalledWith("Integrity fingerprints copied"));
    expect(showError).not.toHaveBeenCalled();
  });
});
