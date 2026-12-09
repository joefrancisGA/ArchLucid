import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { POLICY_PACKS_REVIEW_ID_QUERY_PARAM } from "@/lib/policy-packs-review-handoff";
import { PolicyPacksContinueLastViewedRow } from "./PolicyPacksContinueLastViewedRow";

vi.mock("next/navigation", () => ({
  usePathname: () => "/governance/policy-packs",
}));

describe("PolicyPacksContinueLastViewedRow", () => {
  it("renders continue row with open link", () => {
    render(
      <PolicyPacksContinueLastViewedRow
        source="recency-fallback"
        viewedAtUtc={null}
        pack={{
          policyPackId: "pack-1",
          tenantId: "tenant-1",
          workspaceId: "workspace-1",
          projectId: "project-1",
          name: "Healthcare baseline",
          description: "desc",
          packType: "custom",
          distributionScope: "workspace",
          status: "active",
          createdUtc: "2026-01-01T00:00:00Z",
          activatedUtc: "2026-01-02T00:00:00Z",
          currentVersion: "1.0.0",
        }}
      />,
    );

    expect(screen.getByTestId("policy-packs-continue-last-viewed-row")).toBeInTheDocument();
    expect(screen.getByText("Healthcare baseline")).toBeInTheDocument();
    expect(screen.getByTestId("policy-packs-continue-last-viewed-source")).toHaveTextContent(
      /Suggested from most recently activated pack/i,
    );
    expect(screen.getByTestId("policy-packs-continue-last-viewed-open")).toHaveAttribute(
      "href",
      "/governance/policy-packs/pack-1",
    );
  });

  it("appends review scope to the detail href when provided", () => {
    render(
      <PolicyPacksContinueLastViewedRow
        source="recent-view"
        viewedAtUtc="2026-01-03T12:00:00Z"
        scopedReviewId="review-42"
        pack={{
          policyPackId: "pack-2",
          tenantId: "tenant-1",
          workspaceId: "workspace-1",
          projectId: "project-1",
          name: "Scoped pack",
          description: "desc",
          packType: "custom",
          distributionScope: "workspace",
          status: "active",
          createdUtc: "2026-01-01T00:00:00Z",
          activatedUtc: "2026-01-02T00:00:00Z",
          currentVersion: "1.0.0",
        }}
      />,
    );

    const href = screen.getByTestId("policy-packs-continue-last-viewed-open").getAttribute("href");

    expect(href).toContain("/governance/policy-packs/pack-2");
    expect(href).toContain(`${POLICY_PACKS_REVIEW_ID_QUERY_PARAM}=review-42`);
    expect(screen.getByTestId("policy-packs-continue-last-viewed-source")).toHaveTextContent(/Last opened/i);
  });
});
