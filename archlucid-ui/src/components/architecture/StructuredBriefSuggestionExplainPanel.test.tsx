import { act, fireEvent, render, screen, waitFor } from "@testing-library/react";
import { describe, expect, it, vi, beforeEach } from "vitest";

import { StructuredBriefSuggestionExplainPanel } from "@/components/architecture/StructuredBriefSuggestionExplainPanel";
import { buildStructuredBriefSuggestionExplainCacheKey, explainStructuredBriefSuggestion } from "@/lib/api/structured-brief-suggestion-explain-api";
import { ApiRequestError } from "@/lib/api-request-error";
import { clearStructuredBriefSuggestionExplainCache } from "@/lib/architecture/structured-brief-suggestion-explain-cache";
import { GUIDED_INTAKE_EXPLAIN_SUGGESTION_LOADING } from "@/lib/guided-intake-copy";

vi.mock("next/navigation", () => ({
  usePathname: () => "/architecture/reviews/new",
  useRouter: () => ({ replace: vi.fn() }),
  useSearchParams: () => new URLSearchParams(),
}));

vi.mock("@/lib/api/structured-brief-suggestion-explain-api", () => ({
  explainStructuredBriefSuggestion: vi.fn(),
  buildStructuredBriefSuggestionExplainCacheKey: vi.fn(async () => "cache-key-1"),
}));

const mockedExplain = vi.mocked(explainStructuredBriefSuggestion);

const sourceText =
  "Architecture overview:\nTenant migration platform with private networking and EU residency goals.";

const explainKey = "constraints:EU data residency";

describe("StructuredBriefSuggestionExplainPanel", () => {
  beforeEach(() => {
    window.history.replaceState({}, "", "/architecture/reviews/new");
    clearStructuredBriefSuggestionExplainCache();
    mockedExplain.mockReset();
    vi.mocked(buildStructuredBriefSuggestionExplainCacheKey).mockReset().mockResolvedValue("cache-key-1");
  });

  it("shows loading state while explanation is fetched", async () => {
    let resolveExplain: ((value: { explanation: string }) => void) | undefined;
    const pending = new Promise<{ explanation: string }>((resolve) => {
      resolveExplain = resolve;
    });
    mockedExplain.mockReturnValue(pending);

    render(
      <StructuredBriefSuggestionExplainPanel
        suggestionKind="Constraint"
        suggestionText="EU data residency"
        sourceText={sourceText}
        explainKey={explainKey}
      />,
    );

    fireEvent.click(screen.getByRole("button", { name: /Explain/i }));

    expect(await screen.findByText(GUIDED_INTAKE_EXPLAIN_SUGGESTION_LOADING)).toBeInTheDocument();

    resolveExplain?.({ explanation: "Loaded after delay." });

    expect(await screen.findByText("Loaded after delay.")).toBeInTheDocument();
  });

  it("opens disclosure and fetches explanation on first click", async () => {
    mockedExplain.mockResolvedValue({
      explanation:
        "Your overview mentioned EU customers. Confirming this tells the review to store data in EU regions only.",
    });

    render(
      <StructuredBriefSuggestionExplainPanel
        suggestionKind="Constraint"
        suggestionText="EU data residency"
        sourceText={sourceText}
        explainKey={explainKey}
        testId="constraint-explain"
      />,
    );

    fireEvent.click(screen.getByRole("button", { name: /Explain/i }));

    expect(
      await screen.findByText(/Confirming this tells the review to store data in EU regions only/i),
    ).toBeInTheDocument();

    expect(mockedExplain).toHaveBeenCalledWith({
      sourceText,
      suggestionKind: "Constraint",
      suggestionText: "EU data residency",
    });
  });

  it.each(["initial URL", "history navigation"])("loads an open explanation from %s exactly once", async (entry) => {
    mockedExplain.mockResolvedValue({ explanation: "Rationale restored from the disclosure URL." });
    const href = "/architecture/reviews/new?" + new URLSearchParams({
      structuredBriefSuggestionExplainKey: explainKey,
    });
    if (entry === "initial URL") {
      window.history.replaceState({}, "", href);
    }

    render(
      <StructuredBriefSuggestionExplainPanel
        suggestionKind="Constraint"
        suggestionText="EU data residency"
        sourceText={sourceText}
        explainKey={explainKey}
      />,
      { reactStrictMode: true },
    );

    if (entry === "history navigation") {
      expect(mockedExplain).not.toHaveBeenCalled();
      act(() => {
        window.history.replaceState({}, "", href);
        window.dispatchEvent(new PopStateEvent("popstate"));
      });
    }

    expect(await screen.findByText("Rationale restored from the disclosure URL.")).toBeInTheDocument();
    expect(mockedExplain).toHaveBeenCalledTimes(1);
  });

  it("waits until the URL-open explanation is enabled before requesting it", async () => {
    window.history.replaceState({}, "", "/architecture/reviews/new?" + new URLSearchParams({
      structuredBriefSuggestionExplainKey: explainKey,
    }));
    mockedExplain.mockResolvedValue({ explanation: "Enabled rationale." });
    const props = { suggestionKind: "Constraint" as const, suggestionText: "EU data residency", sourceText, explainKey };

    const { rerender } = render(<StructuredBriefSuggestionExplainPanel {...props} disabled />);
    expect(screen.getByRole("button", { name: /Explain/i })).toBeDisabled();
    expect(mockedExplain).not.toHaveBeenCalled();

    rerender(<StructuredBriefSuggestionExplainPanel {...props} />);
    expect(await screen.findByText("Enabled rationale.")).toBeInTheDocument();
    expect(mockedExplain).toHaveBeenCalledTimes(1);
  });

  it("hides the rationale after a source edit and waits for an explicit refresh", async () => {
    const nextSource = "Architecture overview revised: store all data in Canada.";
    vi.mocked(buildStructuredBriefSuggestionExplainCacheKey).mockImplementation(async ({ sourceText }) => sourceText);
    mockedExplain
      .mockResolvedValueOnce({ explanation: "Explained from the original source." })
      .mockResolvedValueOnce({ explanation: "Explained from the revised source." });
    const suggestion = { suggestionKind: "Constraint" as const, suggestionText: "Data residency", explainKey };
    const { rerender } = render(<StructuredBriefSuggestionExplainPanel {...suggestion} sourceText={sourceText} />);
    fireEvent.click(screen.getByRole("button", { name: /Explain/i }));
    expect(await screen.findByText("Explained from the original source.")).toBeVisible();

    rerender(<StructuredBriefSuggestionExplainPanel {...suggestion} sourceText={nextSource} />);

    expect(screen.queryByText("Explained from the original source.")).not.toBeInTheDocument();
    expect(mockedExplain).toHaveBeenCalledTimes(1);

    fireEvent.click(screen.getByRole("button", { name: "Refresh explanation" }));
    expect(await screen.findByText("Explained from the revised source.")).toBeVisible();
    expect(mockedExplain).toHaveBeenLastCalledWith({
      suggestionKind: "Constraint", suggestionText: "Data residency", sourceText: nextSource,
    });
  });

  it("ignores a previous source's explanation that resolves after the revised source", async () => {
    const oldResponse = Promise.withResolvers<{ explanation: string }>();
    vi.mocked(buildStructuredBriefSuggestionExplainCacheKey).mockImplementation(async ({ sourceText }) => sourceText);
    mockedExplain
      .mockReturnValueOnce(oldResponse.promise)
      .mockResolvedValueOnce({ explanation: "Current source rationale." });
    const suggestion = { suggestionKind: "Constraint" as const, suggestionText: "Data residency", explainKey };
    const { rerender } = render(<StructuredBriefSuggestionExplainPanel {...suggestion} sourceText={sourceText} />);
    fireEvent.click(screen.getByRole("button", { name: /Explain/i }));
    await waitFor(() => expect(mockedExplain).toHaveBeenCalledTimes(1));

    rerender(<StructuredBriefSuggestionExplainPanel {...suggestion} sourceText="Revised architecture overview." />);
    expect(mockedExplain).toHaveBeenCalledTimes(1);
    fireEvent.click(screen.getByRole("button", { name: "Refresh explanation" }));
    expect(await screen.findByText("Current source rationale.")).toBeVisible();

    await act(async () => { oldResponse.resolve({ explanation: "Outdated rationale." }); });
    expect(screen.queryByText("Outdated rationale.")).not.toBeInTheDocument();
    expect(screen.getByText("Current source rationale.")).toBeVisible();
  });

  it("shows inline error and allows retry without blocking the row", async () => {
    mockedExplain
      .mockRejectedValueOnce(
        new ApiRequestError("Monthly AI budget exhausted.", {
          problem: null,
          correlationId: null,
          httpStatus: 429,
        }),
      )
      .mockResolvedValueOnce({
        explanation: "Retry succeeded with EU residency context.",
      });

    render(
      <StructuredBriefSuggestionExplainPanel
        suggestionKind="Constraint"
        suggestionText="EU data residency"
        sourceText={sourceText}
        explainKey={explainKey}
      />,
    );

    fireEvent.click(screen.getByRole("button", { name: /Explain/i }));

    expect(await screen.findByText("Monthly AI budget exhausted.")).toBeInTheDocument();

    fireEvent.click(screen.getByTestId("structured-brief-suggestion-explain-retry"));

    expect(await screen.findByText("Retry succeeded with EU residency context.")).toBeInTheDocument();
    expect(mockedExplain).toHaveBeenCalledTimes(2);
  });

  it("uses cache on second open without a second fetch", async () => {
    mockedExplain.mockResolvedValue({
      explanation: "Cached EU residency explanation.",
    });

    render(
      <StructuredBriefSuggestionExplainPanel
        suggestionKind="Constraint"
        suggestionText="EU data residency"
        sourceText={sourceText}
        explainKey={explainKey}
      />,
    );

    fireEvent.click(screen.getByRole("button", { name: /Explain/i }));
    expect(await screen.findByText("Cached EU residency explanation.")).toBeInTheDocument();

    fireEvent.click(screen.getByRole("button", { name: /Explain/i }));
    fireEvent.click(screen.getByRole("button", { name: /Explain/i }));

    await waitFor(() => {
      expect(mockedExplain).toHaveBeenCalledTimes(1);
    });
  });
});
