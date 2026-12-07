import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { EvidenceContradictionReviewMount } from "./EvidenceContradictionReviewMount";

vi.mock("@/lib/findings/use-evidence-contradiction-engineering-case-link", () => ({
  useEvidenceContradictionEngineeringCaseLink: () => ({
    href: "/api/proxy/v1/reviews/case-1/engineering-impacts",
    loading: false,
  }),
}));

describe("EvidenceContradictionReviewMount", () => {
  const review = {
    observations: [
      { value: "true", source: "capture-a", evidenceReference: "receipt-a", provenance: "ObservedFact" },
      { value: "false", source: "capture-b", evidenceReference: "receipt-b", provenance: "ObservedFact" },
    ],
    nextStep: "Compare both receipts.",
  };

  it("offers engineering case impacts when run and finding identifiers are present", () => {
    render(
      <EvidenceContradictionReviewMount
        review={review}
        runId="run-1"
        findingId="finding-1"
      />,
    );

    expect(screen.getByRole("link", { name: "Open engineering case impacts" }))
      .toHaveAttribute("href", "/api/proxy/v1/reviews/case-1/engineering-impacts");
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