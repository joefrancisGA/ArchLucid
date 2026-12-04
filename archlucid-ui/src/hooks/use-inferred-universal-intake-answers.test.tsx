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
