import { act, render, screen } from "@testing-library/react";
import { afterEach, describe, expect, it } from "vitest";

import { CompareToBaselineCta } from "@/components/CompareToBaselineCta";
import { COMPARE_BASELINE_RUN_STORAGE_KEY, persistCompareBaselineRunId } from "@/lib/compare-baseline-run";

describe("CompareToBaselineCta", () => {
  afterEach(() => {
    window.localStorage.removeItem(COMPARE_BASELINE_RUN_STORAGE_KEY);
  });

  it("renders nothing when no baseline is set", () => {
    render(<CompareToBaselineCta currentRunId="run-a" />);
    expect(screen.queryByTestId("compare-to-baseline-banner")).toBeNull();
  });

  it("renders nothing when this run is the baseline", () => {
    persistCompareBaselineRunId("run-a");
    render(<CompareToBaselineCta currentRunId="run-a" />);
    expect(screen.queryByTestId("compare-to-baseline-banner")).toBeNull();
  });

  it("renders compare link when baseline differs from current", () => {
    persistCompareBaselineRunId("baseline-1");
    render(<CompareToBaselineCta currentRunId="run-b" />);
    const link = screen.getByTestId("compare-to-baseline-link");
    expect(link).toHaveAttribute("href", expect.stringContaining("baseline-1"));
    expect(link.getAttribute("href")).toContain("run-b");
    expect(screen.getByTestId("compare-to-baseline-banner")).toHaveTextContent("prior review");
    expect(screen.getByTestId("compare-to-baseline-banner").textContent?.toLowerCase()).not.toContain("prior run");
  });

  it("removes a stale CTA when another tab clears local storage", () => {
    persistCompareBaselineRunId("baseline-1");
    render(<CompareToBaselineCta currentRunId="run-b" />);
    expect(screen.getByRole("link", { name: "Compare to baseline" })).toBeInTheDocument();

    act(() => {
      window.localStorage.clear();
      window.dispatchEvent(new StorageEvent("storage", { key: null, storageArea: window.localStorage }));
    });

    expect(screen.queryByRole("link", { name: "Compare to baseline" })).not.toBeInTheDocument();
  });

  it("updates the comparison target when the baseline changes in this tab", () => {
    persistCompareBaselineRunId("baseline-1");
    render(<CompareToBaselineCta currentRunId="run-b" />);

    const link = screen.getByRole("link", { name: "Compare to baseline" });
    expect(link.getAttribute("href")).toContain("baseline-1");

    act(() => {
      persistCompareBaselineRunId("baseline-2");
    });

    expect(link.getAttribute("href")).toContain("baseline-2");
    expect(link.getAttribute("href")).not.toContain("baseline-1");

    act(() => {
      persistCompareBaselineRunId("run-b");
    });

    expect(screen.queryByRole("link", { name: "Compare to baseline" })).not.toBeInTheDocument();
  });
});
