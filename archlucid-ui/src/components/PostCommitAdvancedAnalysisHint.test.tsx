import { render, screen } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import { CUSTOMER_INTAKE_SAMPLE_RUN_ID } from "@/lib/samples/customer-intake-modernization/definition";
import { getShowcaseCompareHref } from "@/lib/buyer/buyer-safe-review-navigation";

const BACKUP_ENV = process.env;

vi.mock("@/hooks/use-prior-same-request-compare-href", () => ({
  usePriorSameRequestCompareHref: () => ({
    compareWithPriorHref: null,
    compareFallbackFailure: null,
    hasSameRequestPrior: false,
  }),
}));

describe("PostCommitAdvancedAnalysisHint", () => {
  beforeEach(() => {
    vi.resetModules();
  });

  afterEach(() => {
    process.env = { ...BACKUP_ENV };
    vi.restoreAllMocks();
  });

  it("surfaces showcase compare CTA on the curated demo run when buyer chrome is enabled", async () => {
    process.env = { ...BACKUP_ENV, NEXT_PUBLIC_DEMO_MODE: "true", NEXT_PUBLIC_DEMO_STATIC_OPERATOR: "false" };

    const { PostCommitAdvancedAnalysisHint: Hint } = await import("@/components/PostCommitAdvancedAnalysisHint");

    render(<Hint runId={CUSTOMER_INTAKE_SAMPLE_RUN_ID} />);

    const compareCta = screen.getByTestId("post-commit-compare-prior-cta");

    expect(compareCta).toHaveAttribute("href", getShowcaseCompareHref());
    expect(compareCta).toHaveTextContent(/view review change comparison/i);
    expect(screen.getByText(/deeper passes below are optional\. most sponsors consume exported deliverables first\./i))
      .toBeInTheDocument();
  });

  it("explains when optional analysis is useful in the full operator shell", async () => {
    process.env = { ...BACKUP_ENV, NEXT_PUBLIC_DEMO_MODE: "false", NEXT_PUBLIC_DEMO_STATIC_OPERATOR: "false" };
    const { PostCommitAdvancedAnalysisHint: Hint } = await import("@/components/PostCommitAdvancedAnalysisHint");

    render(<Hint runId="review-42" />);

    expect(screen.getByText(/none of this is required to judge first-pilot value\. use these tools only/i))
      .toBeInTheDocument();
  });
});
