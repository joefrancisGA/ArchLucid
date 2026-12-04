import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { fireEvent, render, screen } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { ReviewClarificationOutcome } from "@/components/runs/ReviewClarificationOutcome";
import { getReviewClarificationQuestions } from "@/lib/api/review-clarification-questions-api";
import type { ReviewClarificationQuestionsResponse } from "@/lib/review-clarification-questions-types";
import type { RunSummary } from "@/types/authority";

vi.mock("@/lib/api/review-clarification-questions-api", () => ({
  getReviewClarificationQuestions: vi.fn(),
}));

vi.mock("@/hooks/use-operator-scope-query-key", () => ({
  useOperatorScopeQueryKey: () => ({ tenantId: "tenant", workspaceId: "workspace", projectId: "project" }),
}));

const run = {
  runId: "1eeeee00-aaaa-4000-8000-111111111111",
  projectId: "project",
  createdUtc: "2026-08-01T00:00:00Z",
  hasFindingsSnapshot: true,
} satisfies RunSummary;

function renderOutcome(review: RunSummary = run) {
  const client = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  return render(
    <QueryClientProvider client={client}>
      <ReviewClarificationOutcome run={review} />
    </QueryClientProvider>,
  );
}

function response(deltaFromPriorRun: ReviewClarificationQuestionsResponse["deltaFromPriorRun"]) {
  return {
    runId: run.runId,
    clarificationRoundAvailable: false,
    questions: [],
    totalDerivedCount: 0,
    deltaFromPriorRun,
  } satisfies ReviewClarificationQuestionsResponse;
}

describe("ReviewClarificationOutcome", () => {
  beforeEach(() => {
    vi.mocked(getReviewClarificationQuestions).mockReset();
  });

  it("loads only on expansion and shows the prior round even when the current round has no questions", async () => {
    vi.mocked(getReviewClarificationQuestions).mockResolvedValue({
      ...response({
        priorRunId: "22222222222222222222222222222222",
        resolvedByEvidenceQuestionIds: ["a", "b"],
        resolvedByAssertionQuestionIds: ["c"],
        stillOpenQuestionIds: [],
      }),
      clarificationRoundAvailable: true,
    });

    renderOutcome();
    const button = screen.getByRole("button", { name: "Clarification outcomes" });
    expect(button).toHaveAttribute("aria-expanded", "false");
    expect(getReviewClarificationQuestions).not.toHaveBeenCalled();
    fireEvent.click(button);

    expect(await screen.findByTestId("review-clarification-outcome-summary")).toHaveTextContent(
      "1 question resolved by your answers · 2 questions resolved by new evidence",
    );
    expect(getReviewClarificationQuestions).toHaveBeenCalledExactlyOnceWith(run.runId);
  });

  it("distinguishes an unavailable prior round from an all-zero result", async () => {
    vi.mocked(getReviewClarificationQuestions).mockResolvedValue(response(null));
    renderOutcome();
    fireEvent.click(screen.getByRole("button", { name: "Clarification outcomes" }));
    expect(await screen.findByText("No prior clarification round applies to this review.")).toBeInTheDocument();
    expect(screen.queryByText(/resolved by new evidence/)).not.toBeInTheDocument();
  });

  it("shows delta rollup when clarificationRoundAvailable is true (TB-2369)", async () => {
    vi.mocked(getReviewClarificationQuestions).mockResolvedValue({
      ...response({
        priorRunId: "22222222222222222222222222222222",
        resolvedByEvidenceQuestionIds: [],
        resolvedByAssertionQuestionIds: ["q-1"],
        stillOpenQuestionIds: ["q-2"],
      }),
      clarificationRoundAvailable: true,
    });

    renderOutcome();
    fireEvent.click(screen.getByRole("button", { name: "Clarification outcomes" }));

    expect(await screen.findByTestId("review-clarification-outcome-summary")).toHaveTextContent(
      "1 question resolved by your answers · 1 question still open from the prior review",
    );
  });

  it("does not fetch for a synthetic row or a review with no findings snapshot", () => {
    renderOutcome({ ...run, demoSeededOverviewInject: true });
    renderOutcome({ ...run, hasFindingsSnapshot: false });
    expect(screen.queryByRole("button", { name: "Clarification outcomes" })).not.toBeInTheDocument();
    expect(getReviewClarificationQuestions).not.toHaveBeenCalled();
  });
});
