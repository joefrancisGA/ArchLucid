import { fireEvent, screen, waitFor } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import { RepeatReviewActivationPrompt } from "@/components/RepeatReviewActivationPrompt";
import { resetOperatorQueryClientForTests } from "@/lib/query/operator-query-client";
import { renderWithOperatorQuery } from "@/testing/render-with-operator-query";

vi.unmock("@/hooks/use-core-pilot-commit-context-query");

vi.mock("@/lib/demo-ui-env", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/lib/demo-ui-env")>();

  return {
    ...actual,
    isBuyerPolishedOperatorShellEnv: vi.fn(() => false),
  };
});

vi.mock("@/lib/query/operator-query-persist-client", () => ({
  setupOperatorQueryClientPersistence: () => {},
}));

vi.mock("@/lib/core-pilot-commit-context", async (importOriginal) => {
  const { createCorePilotCommitContextModuleMock } = await import("@/testing/core-pilot-commit-context.mock");

  return createCorePilotCommitContextModuleMock(importOriginal);
});

describe("RepeatReviewActivationPrompt", () => {
  beforeEach(() => {
    sessionStorage.clear();
    resetOperatorQueryClientForTests();
  });

  afterEach(() => {
    sessionStorage.clear();
    vi.clearAllMocks();
  });

  it("shows loading state while commit context is pending", async () => {
    const { fetchCorePilotCommitContext } = await import("@/lib/core-pilot-commit-context");

    vi.mocked(fetchCorePilotCommitContext).mockImplementation(() => new Promise(() => {}));

    renderWithOperatorQuery(<RepeatReviewActivationPrompt />);

    expect(screen.getByTestId("repeat-review-activation-loading")).toBeInTheDocument();
    expect(screen.getByText(/loading repeat-review options/i)).toBeInTheDocument();
  });

  it("surfaces load failure with retry instead of rendering nothing", async () => {
    const { fetchCorePilotCommitContext } = await import("@/lib/core-pilot-commit-context");

    vi.mocked(fetchCorePilotCommitContext).mockRejectedValue(new Error("runs list unavailable"));

    renderWithOperatorQuery(<RepeatReviewActivationPrompt />);

    expect(await screen.findByTestId("repeat-review-activation-error")).toBeInTheDocument();

    vi.mocked(fetchCorePilotCommitContext).mockResolvedValue({
      hasCommittedManifest: true,
      committedReviewCount: 1,
      latestRunId: "run-1",
      firstCommittedRunId: "run-1",
      secondCommittedRunId: null,
      latestRunReadyToFinalize: false,
    });

    fireEvent.click(screen.getByRole("button", { name: "Retry" }));

    await waitFor(() => {
      expect(screen.getByTestId("repeat-review-activation")).toBeInTheDocument();
    });
  });
});