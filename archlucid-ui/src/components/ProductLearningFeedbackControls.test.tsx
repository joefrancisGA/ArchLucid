import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import {
  buyerPolishedShellVitestOverride,
  extendBuyerPolishedShellVitestMock,
} from "@/testing/buyer-polished-shell-vitest-override";

vi.mock("@/lib/demo-ui-env", async (importOriginal) =>
  extendBuyerPolishedShellVitestMock(importOriginal),
);

import { ProductLearningFeedbackControls } from "./ProductLearningFeedbackControls";

const submitProductLearningSignal = vi.hoisted(() => vi.fn());

vi.mock("@/lib/api", () => ({
  submitProductLearningSignal: (...args: unknown[]) => submitProductLearningSignal(...args),
}));

describe("ProductLearningFeedbackControls", () => {
  beforeEach(() => {
    buyerPolishedShellVitestOverride.value = false;
  });

  afterEach(() => {
    buyerPolishedShellVitestOverride.value = null;
  });

  it("submits a scoped trusted signal with optional comment", async () => {
    submitProductLearningSignal.mockResolvedValue(undefined);

    render(
      <ProductLearningFeedbackControls
        runId="11111111-1111-1111-1111-111111111111"
        manifestVersion="v1"
        subjectType="Finding"
        artifactHint="finding:f-1"
        patternKey="finding-rule:r-1"
        detail={{ findingId: "f-1" }}
      />,
    );

    fireEvent.change(screen.getByPlaceholderText(/optional feedback note/i), {
      target: { value: "Evidence was clear." },
    });
    fireEvent.click(screen.getByRole("button", { name: "Trusted" }));

    await waitFor(() => {
      expect(submitProductLearningSignal).toHaveBeenCalledWith(
        expect.objectContaining({
          architectureRunId: "11111111-1111-1111-1111-111111111111",
          authorityRunId: "11111111-1111-1111-1111-111111111111",
          manifestVersion: "v1",
          subjectType: "Finding",
          disposition: "Trusted",
          artifactHint: "finding:f-1",
          patternKey: "finding-rule:r-1",
          commentShort: "Evidence was clear.",
        }),
      );
    });
    expect(screen.getByText("Feedback saved.")).toBeInTheDocument();
  });

  it("does not send non-guid demo run ids to scoped run fields", async () => {
    submitProductLearningSignal.mockResolvedValue(undefined);

    render(<ProductLearningFeedbackControls runId="claims-intake-demo" subjectType="RunOutput" />);

    fireEvent.click(screen.getByRole("button", { name: "Follow up" }));

    await waitFor(() => {
      expect(submitProductLearningSignal).toHaveBeenCalledWith(
        expect.not.objectContaining({
          architectureRunId: expect.any(String),
          authorityRunId: expect.any(String),
        }),
      );
    });
  });

  it("preserves the comment after a failed save so the user can retry", async () => {
    submitProductLearningSignal.mockRejectedValueOnce(new Error("Request failed"));
    submitProductLearningSignal.mockResolvedValueOnce(undefined);
    render(<ProductLearningFeedbackControls subjectType="Finding" />);

    const comment = screen.getByRole("textbox", { name: "Optional feedback comment" });
    fireEvent.change(comment, { target: { value: "Check the evidence." } });
    fireEvent.click(screen.getByRole("button", { name: "Trusted" }));

    expect(await screen.findByRole("alert")).toHaveTextContent("Could not save feedback.");
    expect(comment).toHaveValue("Check the evidence.");

    fireEvent.click(screen.getByRole("button", { name: "Trusted" }));

    expect(await screen.findByRole("status")).toHaveTextContent("Feedback saved.");
    expect(submitProductLearningSignal).toHaveBeenLastCalledWith(
      expect.objectContaining({ disposition: "Trusted", commentShort: "Check the evidence." }),
    );
    expect(comment).toHaveValue("");
  });
});
