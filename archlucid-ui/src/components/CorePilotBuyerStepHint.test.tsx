import { START_REVIEW_LABEL } from "@/lib/architecture/architecture-workflow-labels";
import { render, screen, waitFor } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

vi.unmock("@/hooks/use-core-pilot-commit-context-query");

vi.mock("@/lib/query/operator-query-persist-client", () => ({
  setupOperatorQueryClientPersistence: () => {},
}));

vi.mock("@/lib/core-pilot-commit-context", async (importOriginal) => {
  const { createCorePilotCommitContextModuleMock } = await import("@/testing/core-pilot-commit-context.mock");

  return createCorePilotCommitContextModuleMock(importOriginal);
});

vi.mock("@/lib/demo-ui-env", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/lib/demo-ui-env")>();
  return {
    ...actual,
  isBuyerPolishedOperatorShellEnv: vi.fn(() => true),
};
});

vi.mock("@/hooks/useProductionDeskChrome", () => ({
  useProductionDeskChrome: () => false,
  useProductionEvalChrome: () => true,
}));

import { CorePilotBuyerStepHint } from "@/components/CorePilotBuyerStepHint";
import { fetchCorePilotCommitContext } from "@/lib/core-pilot-commit-context";
import { resetOperatorQueryClientForTests } from "@/lib/query/operator-query-client";
import { isBuyerPolishedOperatorShellEnv } from "@/lib/demo-ui-env";
import { renderWithOperatorQuery } from "@/testing/render-with-operator-query";

const mockedFetch = vi.mocked(fetchCorePilotCommitContext);
const mockedBuyerShell = vi.mocked(isBuyerPolishedOperatorShellEnv);

describe("CorePilotBuyerStepHint", () => {
  beforeEach(() => {
    sessionStorage.clear();
    resetOperatorQueryClientForTests();
  });

  afterEach(() => {
    vi.clearAllMocks();
    mockedBuyerShell.mockReturnValue(true);
  });

  beforeEach(() => {
    mockedFetch.mockResolvedValue({
      hasCommittedManifest: false,
      latestRunId: null,
      firstCommittedRunId: null,
      latestRunReadyToFinalize: false,
      committedReviewCount: 0,
      secondCommittedRunId: null,
      sealedReviewRecord: null,
    });
  });

  it("renders nothing when buyer shell is off", async () => {
    mockedBuyerShell.mockReturnValue(false);
    const { container } = renderWithOperatorQuery(<CorePilotBuyerStepHint />);

    await waitFor(() => {
      expect(mockedFetch).not.toHaveBeenCalled();
    });

    expect(container.firstChild).toBeNull();
  });

  it("does not present Intake as verified when review inventory is unavailable", async () => {
    mockedFetch.mockResolvedValueOnce({
      hasCommittedManifest: false,
      latestRunId: null,
      firstCommittedRunId: null,
      latestRunReadyToFinalize: false,
      committedReviewCount: 0,
      secondCommittedRunId: null,
      sealedReviewRecord: null,
      reviewLookupUnavailable: true,
    });

    renderWithOperatorQuery(<CorePilotBuyerStepHint />);

    expect(await screen.findByTestId("core-pilot-review-status-unavailable")).toBeInTheDocument();
    expect(screen.getByRole("link", { name: "Open Reviews" })).toHaveAttribute("href", "/architecture/reviews");
    expect(screen.queryByTestId("core-pilot-buyer-step-badge")).not.toBeInTheDocument();
    expect(screen.queryByRole("link", { name: START_REVIEW_LABEL })).not.toBeInTheDocument();
  });

  it("shows Step 1 of 5 · Intake and Start review when no runs", async () => {
    renderWithOperatorQuery(<CorePilotBuyerStepHint />);

    await waitFor(() => {
      expect(screen.getByTestId("core-pilot-buyer-step-hint")).toBeInTheDocument();
    });

    expect(screen.getByTestId("core-pilot-buyer-step-badge")).toHaveTextContent("Step 1 of 5 · Intake");
    expect(screen.getByRole("link", { name: START_REVIEW_LABEL })).toHaveAttribute("href", "/architecture/reviews/new");
  });

  it("shows Step 2 of 5 · Execute when a run exists without commit", async () => {
    mockedFetch.mockResolvedValue({
      hasCommittedManifest: false,
      latestRunId: "run-abc",
      firstCommittedRunId: null,
      latestRunReadyToFinalize: false,
      committedReviewCount: 0,
      secondCommittedRunId: null,
      sealedReviewRecord: null,
    });

    renderWithOperatorQuery(<CorePilotBuyerStepHint />);

    await waitFor(() => {
      expect(screen.getByTestId("core-pilot-buyer-step-badge")).toHaveTextContent("Step 2 of 5 · Execute");
    });

    expect(screen.getByRole("link", { name: "Open your in-progress review" })).toHaveAttribute(
      "href",
      "/architecture/reviews/run-abc",
    );
  });

  it("shows the same Finalize checkpoint when the review is ready", async () => {
    mockedFetch.mockResolvedValue({
      hasCommittedManifest: false,
      latestRunId: "run-abc",
      firstCommittedRunId: null,
      latestRunReadyToFinalize: true,
      committedReviewCount: 0,
      secondCommittedRunId: null,
      sealedReviewRecord: null,
    });

    renderWithOperatorQuery(<CorePilotBuyerStepHint />);

    expect(await screen.findByTestId("core-pilot-buyer-step-badge")).toHaveTextContent("Step 3 of 5 · Finalize");
  });

  it("shows Step 4 of 5 · Export when committed", async () => {
    mockedFetch.mockResolvedValue({
      hasCommittedManifest: true,
      latestRunId: "run-latest",
      firstCommittedRunId: "run-gold",
      latestRunReadyToFinalize: false,
      committedReviewCount: 0,
      secondCommittedRunId: null,
      sealedReviewRecord: null,
    });

    renderWithOperatorQuery(<CorePilotBuyerStepHint />);

    await waitFor(() => {
      expect(screen.getByTestId("core-pilot-buyer-step-badge")).toHaveTextContent("Step 4 of 5 · Export");
    });

    expect(screen.getByRole("link", { name: "Open review" })).toHaveAttribute("href", "/architecture/reviews/run-gold");
  });
});
