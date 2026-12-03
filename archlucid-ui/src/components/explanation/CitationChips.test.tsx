import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import type { CitationReference } from "@/types/explanation";

const demoUiEnvMock = { buyerPolishedShell: false };

vi.mock("@/lib/demo-ui-env", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/lib/demo-ui-env")>();

  return {
    ...actual,
    isBuyerPolishedOperatorShellEnv: () => demoUiEnvMock.buyerPolishedShell,
  };
});

vi.mock("@/hooks/useProductionDeskChrome", () => ({
  useProductionDeskChrome: () => false,
  useProductionEvalChrome: () => true,
}));

import { CitationChips } from "@/components/explanation/CitationChips";

describe("CitationChips", () => {
  const base: CitationReference = {
    kind: "Finding",
    id: "finding-123",
    runId: null,
    label: "Example finding",
  };

  it("links Finding citations to in-page anchors in operator shells", () => {
    demoUiEnvMock.buyerPolishedShell = false;
    render(<CitationChips citations={[base]} runId="run-a" />);

    const link = screen.getByRole("link", { name: /Finding: Example finding/i });
    expect(link.getAttribute("href")).toBe("/architecture/reviews/run-a#finding-finding-123");
  });

  it("does not invent review deep links when run id is missing (P-07)", () => {
    demoUiEnvMock.buyerPolishedShell = true;
    render(<CitationChips citations={[base]} runId="   " />);

    expect(screen.queryByRole("link")).toBeNull();
    expect(screen.getByText(/Example finding/)).toBeInTheDocument();
  });

  it("does not link citations with empty ids", () => {
    demoUiEnvMock.buyerPolishedShell = false;
    render(
      <CitationChips
        citations={[{ ...base, id: "  " }]}
        runId="run-a"
      />,
    );

    expect(screen.queryByRole("link")).toBeNull();
    expect(screen.getByText(/Citation link was not stored\./)).toBeInTheDocument();
  });

  it.each([
    { buyerPolished: false, storedId: undefined },
    { buyerPolished: true, storedId: null },
  ])("keeps the other citations visible when a stored id is $storedId", ({ buyerPolished, storedId }) => {
    demoUiEnvMock.buyerPolishedShell = buyerPolished;
    // A partial persisted response can omit an id despite the current API schema requiring it.
    const incomplete = { ...base, id: storedId, label: "Older finding" } as unknown as CitationReference;
    render(<CitationChips citations={[incomplete, base]} runId="run-a" />);

    expect(screen.getByText(/Citation link was not stored\./)).toBeInTheDocument();
    expect(screen.getAllByRole("link")).toHaveLength(1);
    expect(screen.getByRole("link", { name: /Finding: Example finding/i })).toHaveAttribute(
      "href",
      buyerPolished ? "/architecture/reviews/run-a?reviewTab=findings&findingId=finding-123" : "/architecture/reviews/run-a#finding-finding-123",
    );
  });

  it("renders stored-empty honesty when citations list is empty", () => {
    demoUiEnvMock.buyerPolishedShell = false;
    render(<CitationChips citations={[]} runId="run-a" />);

    expect(screen.getByTestId("citation-chips-empty")).toBeInTheDocument();
    expect(screen.getByText(/Citations were stored empty\./)).toBeInTheDocument();
  });

  it("renders not-stored honesty when citations are omitted", () => {
    demoUiEnvMock.buyerPolishedShell = false;
    render(<CitationChips citations={undefined} runId="run-a" />);

    expect(screen.getByText(/Citations were not stored on this explanation\./)).toBeInTheDocument();
  });

  it("links Finding citations to the findings route in buyer-polished shells", () => {
    demoUiEnvMock.buyerPolishedShell = true;
    render(<CitationChips citations={[base]} runId="run-a" />);

    const link = screen.getByRole("link", { name: /Finding: Example finding/i });
    expect(link.getAttribute("href")).toBe("/architecture/reviews/run-a?reviewTab=findings&findingId=finding-123");
  });
});
