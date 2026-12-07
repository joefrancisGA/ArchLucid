import { render, screen } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { EvidenceContradictionReviewMount } from "./EvidenceContradictionReviewMount";

const caseLinkMock = vi.hoisted(() => vi.fn());

vi.mock("@/lib/findings/use-evidence-contradiction-engineering-case-link", () => ({
  useEvidenceContradictionEngineeringCaseLink: (...args: unknown[]) => caseLinkMock(...args),
}));

describe("EvidenceContradictionReviewMount", () => {
  const review = {
    observations: [
      { value: "true", source: "capture-a", evidenceReference: "receipt-a", provenance: "ObservedFact" },
      { value: "false", source: "capture-b", evidenceReference: "receipt-b", provenance: "ObservedFact" },
    ],
    nextStep: "Compare both receipts.",
  };

  beforeEach(() => {
    caseLinkMock.mockReset();
    caseLinkMock.mockReturnValue({
      href: "/governance/infrastructure/engineering-coverage-impacts?caseId=x&runId=run-1&snapshotId=snap-1",
      loading: false,
    });
  });

  it("offers engineering case impacts when run and finding identifiers are present", () => {
    render(
      <EvidenceContradictionReviewMount
        review={review}
        runId="run-1"
        findingId="finding-1"
        snapshotId="snap-1"
      />,
    );

    expect(screen.getByRole("link", { name: "Open engineering case impacts" }))
      .toHaveAttribute("href", expect.stringContaining("snapshotId=snap-1"));
    expect(caseLinkMock).toHaveBeenCalledWith("run-1", "finding-1", "snap-1");
  });

  it("exposes hub/drift-style testId when callers pass run and finding identifiers", () => {
    render(
      <EvidenceContradictionReviewMount
        review={review}
        runId="run-hub"
        findingId="finding-hub"
        testId="infra-diagram-evidence-contradiction-review-0"
      />,
    );

    const mount = screen.getByTestId("infra-diagram-evidence-contradiction-review-0");
    expect(mount).toBeInTheDocument();
    expect(screen.getByRole("link", { name: "Open engineering case impacts" })).toBeInTheDocument();
  });
});