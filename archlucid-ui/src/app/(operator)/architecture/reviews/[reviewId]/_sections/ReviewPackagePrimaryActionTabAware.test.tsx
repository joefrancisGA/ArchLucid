import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

vi.mock("next/navigation", () => ({
  useSearchParams: () => new URLSearchParams("reviewTab=overview"),
}));

const reviewPackagePrimaryActionPropsMock = vi.hoisted(() => ({
  latest: null as Record<string, unknown> | null,
}));

vi.mock("./ReviewPackagePrimaryAction", () => ({
  ReviewPackagePrimaryAction: (props: Record<string, unknown>) => {
    reviewPackagePrimaryActionPropsMock.latest = props;
    const demoted = props.demoted === true;
    const action = props.action as { label: string };

    return (
      <div data-testid="review-package-primary-action-mock" data-demoted={demoted ? "true" : "false"}>
        {action.label}
      </div>
    );
  },
}));

import { ReviewPackagePrimaryActionTabAware } from "./ReviewPackagePrimaryActionTabAware";

describe("ReviewPackagePrimaryActionTabAware", () => {
  it("demotes the tab-aware primary when Do this next owns the page primary", () => {
    render(
      <ReviewPackagePrimaryActionTabAware
        action={{
          kind: "review-findings",
          label: "Review findings",
          href: "/architecture/reviews/run-1?reviewTab=findings",
        }}
        runId="run-1"
        hasGoldenManifest={false}
        commitBlockedReason={null}
        primaryActionContext={{
          runId: "run-1",
          manifestId: null,
          hasCommitBlockingFailures: false,
          blockingFindingCount: 0,
          buyerPolishedArtifactTable: false,
          operatorGovernanceDecision: null,
          manifestStatus: "Draft",
          runCompleted: false,
        }}
        pagePrimaryOwnedElsewhere
      />,
    );

    expect(screen.getByTestId("review-package-primary-action-mock")).toHaveAttribute("data-demoted", "true");
  });

  it("IP-010: forwards parentArchitectureId into ReviewPackagePrimaryAction", () => {
    reviewPackagePrimaryActionPropsMock.latest = null;

    render(
      <ReviewPackagePrimaryActionTabAware
        action={{
          kind: "finalize-package",
          label: "Finalize review",
          href: null,
        }}
        runId="run-1"
        hasGoldenManifest={false}
        commitBlockedReason={null}
        parentArchitectureId="architecture-identity-001"
        primaryActionContext={{
          runId: "run-1",
          manifestId: "man-1",
          hasCommitBlockingFailures: false,
          blockingFindingCount: 0,
          buyerPolishedArtifactTable: false,
          operatorGovernanceDecision: null,
          manifestStatus: "Draft",
          runCompleted: false,
        }}
      />,
    );

    expect(reviewPackagePrimaryActionPropsMock.latest?.parentArchitectureId).toBe("architecture-identity-001");
  });
});
