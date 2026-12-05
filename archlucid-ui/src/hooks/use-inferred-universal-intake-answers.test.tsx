import { act, cleanup, renderHook, waitFor } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";

import { useInferredUniversalIntakeAnswers } from "@/hooks/use-inferred-universal-intake-answers";
import { peekBinaryArchitectureDocumentText } from "@/lib/evidence-readable-text";
import { extractEvidenceDocumentText } from "@/lib/extract-evidence-document-text";

vi.mock("@/lib/extract-evidence-document-text", () => ({
  extractEvidenceDocumentText: vi.fn(),
}));

const mockedExtract = vi.mocked(extractEvidenceDocumentText);

afterEach(() => {
  cleanup();
  mockedExtract.mockReset();
});

describe("useInferredUniversalIntakeAnswers document retry", () => {
  it("ignores progress and completion from a document that was replaced", async () => {
    type Extraction = Awaited<ReturnType<typeof extractEvidenceDocumentText>>;
    const oldExtraction = Promise.withResolvers<Extraction>();
    const newExtraction = Promise.withResolvers<Extraction>();
    mockedExtract.mockReturnValueOnce(oldExtraction.promise).mockReturnValueOnce(newExtraction.promise);
    const oldFile = new File(["first"], "old.pdf", { type: "application/pdf" });
    const newFile = new File(["second"], "new.pdf", { type: "application/pdf" });
    const onAnswersChange = vi.fn();
    const { result, rerender } = renderHook(
      ({ evidenceFiles }) => useInferredUniversalIntakeAnswers({
        briefText: "",
        evidenceFiles,
        answers: {},
        onAnswersChange,
        blocksLlmRephrase: true,
      }),
      { initialProps: { evidenceFiles: [oldFile] } },
    );
    await waitFor(() => expect(mockedExtract).toHaveBeenCalledTimes(1));

    rerender({ evidenceFiles: [newFile] });
    await waitFor(() => expect(mockedExtract).toHaveBeenCalledTimes(2));
    await act(async () => {
      oldExtraction.resolve({ ok: true, text: "A discarded architecture used PostgreSQL for all purchases.", truncated: false });
    });

    await waitFor(() => {
      expect(result.current.isExtractingEvidenceText).toBe(true);
      expect(result.current.evidenceExtractionProgress).toMatchObject({
        phase: "processing", documentNames: ["new.pdf"], completion: null,
      });
      expect(onAnswersChange).not.toHaveBeenCalled();
    });

    const currentText = "The current architecture reconciles purchases through an order management service.";
    await act(async () => {
      newExtraction.resolve({ ok: true, text: currentText, truncated: false });
    });

    await waitFor(() => {
      expect(result.current.evidenceExtractionProgress.completion?.extractedCharacterCount).toBe(currentText.length);
    });
  });

  it.each(["non-success result", "rejected request"])(
    "lets an explicit suggestion retry recover from a %s without retrying on brief edits",
    async (failure) => {
      if (failure === "non-success result") {
        mockedExtract.mockResolvedValueOnce({ ok: false, message: "Temporarily unavailable" });
      } else {
        mockedExtract.mockRejectedValueOnce(new TypeError("Request interrupted"));
      }

      const recovered = "Customer orders are reconciled through an existing order management service.";
      const readable = "The audit team receives a monthly summary of reconciled orders.";
      mockedExtract
        .mockResolvedValueOnce({ ok: true, text: readable, truncated: false })
        .mockResolvedValueOnce({ ok: true, text: recovered, truncated: false });

      const affected = new File(["example"], "requirements.pdf", { type: "application/pdf" });
      const unaffected = new File(["example"], "audit.docx");
      const evidenceFiles = [affected, unaffected];
      const answers = {};
      const onAnswersChange = vi.fn();
      const { result, rerender } = renderHook(
        ({ briefText }) => useInferredUniversalIntakeAnswers({
          briefText,
          evidenceFiles,
          answers,
          onAnswersChange,
          blocksLlmRephrase: true,
        }),
        { initialProps: { briefText: "" } },
      );

      await waitFor(() => {
        expect(result.current.isExtractingEvidenceText).toBe(false);
        expect(peekBinaryArchitectureDocumentText(affected)).toBeNull();
        expect(peekBinaryArchitectureDocumentText(unaffected)).toBe(readable);
      });

      await act(async () => {
        rerender({ briefText: "The operations team owns the review." });
      });
      expect(mockedExtract.mock.calls.map(([file]) => file)).toEqual([affected, unaffected]);

      await act(async () => {
        result.current.suggestAnswersFromEvidence();
      });
      expect(mockedExtract.mock.calls.map(([file]) => file)).toEqual([affected, unaffected, affected]);
      expect(peekBinaryArchitectureDocumentText(affected)).toBe(recovered);
      expect(result.current.evidenceExtractionProgress.phase).toBe("complete");
      expect(result.current.evidenceExtractionProgress.completion?.extractedCharacterCount)
        .toBe(recovered.length + readable.length);

      await act(async () => {
        result.current.suggestAnswersFromEvidence();
      });
      expect(mockedExtract).toHaveBeenCalledTimes(3);
    },
  );
});
