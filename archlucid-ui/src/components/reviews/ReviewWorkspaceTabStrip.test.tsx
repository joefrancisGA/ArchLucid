import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { ReviewWorkspaceTabStrip } from "@/components/reviews/ReviewWorkspaceTabStrip";
import { resolveReviewDetailVisibleTabs } from "@/lib/resolve-review-detail-visible-tabs";
import { REVIEW_DETAIL_TAB_LABELS, type ReviewDetailTabId } from "@/lib/review-detail-workspace-tabs";

describe("ReviewWorkspaceTabStrip", () => {
  it("renders all workspace tabs in the desktop strip without a More menu", () => {
    const resolved = resolveReviewDetailVisibleTabs({
      manifestId: "manifest-1",
      showProgressTracker: false,
      runCompleted: true,
    });
    const onTabChange = vi.fn();

    render(
      <ReviewWorkspaceTabStrip
        lifecycle="finalized"
        activeTab="activity"
        resolvedTabs={resolved}
        onTabChange={onTabChange}
      />,
    );

    expect(resolved.moreTabIds).toEqual([]);
    expect(screen.queryByTestId("review-detail-workspace-tab-divider")).toBeNull();
    expect(screen.queryByTestId("review-detail-workspace-tab-additional-label")).toBeNull();
  });

  it("renders all workspace tabs in the desktop strip and a mobile section picker", () => {
    const resolved = resolveReviewDetailVisibleTabs({
      manifestId: "manifest-1",
      showProgressTracker: false,
      runCompleted: true,
    });
    const onTabChange = vi.fn();
    const allTabIds = [...resolved.visibleTabIds, ...resolved.moreTabIds];

    render(
      <ReviewWorkspaceTabStrip
        lifecycle="finalized"
        activeTab="activity"
        resolvedTabs={resolved}
        onTabChange={onTabChange}
      />,
    );

    for (const tabId of allTabIds) {
      expect(screen.getByTestId(`review-detail-workspace-tab-${tabId}`)).toBeInTheDocument();
      expect(screen.getByRole("tab", { name: new RegExp(REVIEW_DETAIL_TAB_LABELS[tabId], "i") })).toBeInTheDocument();
    }

    expect(screen.getByText("Review section")).toBeInTheDocument();
    expect(screen.getByTestId("review-detail-workspace-sections-select")).toBeInTheDocument();
  });

  it("switches tabs through the primary strip", () => {
    const resolved = resolveReviewDetailVisibleTabs({
      manifestId: null,
      showProgressTracker: false,
      runCompleted: false,
    });
    const onTabChange = vi.fn();

    render(
      <ReviewWorkspaceTabStrip
        lifecycle="finalized"
        activeTab="overview"
        resolvedTabs={resolved}
        onTabChange={onTabChange}
      />,
    );

    const architectureTab = screen.getByTestId("review-detail-workspace-tab-architecture");
    fireEvent.click(architectureTab);

    expect(onTabChange).toHaveBeenCalledWith("architecture" satisfies ReviewDetailTabId);
  });

  it("switches sections with plain arrows but preserves the browser's Ctrl+Home", () => {
    const resolved = resolveReviewDetailVisibleTabs({
      manifestId: "manifest-1",
      showProgressTracker: false,
      runCompleted: true,
    });
    const onTabChange = vi.fn();
    render(<ReviewWorkspaceTabStrip lifecycle="finalized" activeTab="activity" resolvedTabs={resolved} onTabChange={onTabChange} />);
    const active = screen.getByTestId("review-detail-workspace-tab-activity");
    active.focus();

    expect(fireEvent.keyDown(active, { key: "Home", ctrlKey: true })).toBe(true);
    expect(active).toHaveFocus();
    expect(onTabChange).not.toHaveBeenCalled();
    fireEvent.keyDown(active, { key: "ArrowRight" });
    const tabIds = [...resolved.visibleTabIds, ...resolved.moreTabIds];
    const expected = tabIds[(tabIds.indexOf("activity") + 1) % tabIds.length];
    expect(onTabChange).toHaveBeenCalledExactlyOnceWith(expected);
    expect(screen.getByTestId(`review-detail-workspace-tab-${expected}`)).toHaveFocus();
  });

  it("switches tabs from the mobile section picker", () => {
    const resolved = resolveReviewDetailVisibleTabs({
      manifestId: null,
      showProgressTracker: false,
      runCompleted: false,
    });
    const onTabChange = vi.fn();
    const targetTab = resolved.visibleTabIds.find((tabId) => tabId !== "overview") ?? "architecture";

    render(
      <ReviewWorkspaceTabStrip
        lifecycle="finalized"
        activeTab="overview"
        resolvedTabs={resolved}
        onTabChange={onTabChange}
      />,
    );

    fireEvent.change(screen.getByTestId("review-detail-workspace-sections-select"), {
      target: { value: targetTab },
    });

    expect(onTabChange).toHaveBeenCalledWith(targetTab);
  });
});
