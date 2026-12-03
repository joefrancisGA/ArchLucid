import { act, fireEvent, render, screen } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import type { ComparisonReplayCostEstimateResponse } from "@/lib/api/comparison-replay-cost-api";
import { ArchitectureComparisonReplayCostSection } from "./ArchitectureComparisonReplayCostSection";

const { estimate, replace } = vi.hoisted(() => ({ estimate: vi.fn(), replace: vi.fn() }));
const search = new URLSearchParams("comparisonRecordId=first");
const router = { replace };

vi.mock("next/navigation", () => ({
  useRouter: () => router,
  useSearchParams: () => search,
}));
vi.mock("@/lib/api/comparison-replay-cost-api", () => ({
  fetchArchitectureComparisonReplayCostEstimate: estimate,
}));
vi.mock("@/hooks/use-comparison-record-query", () => ({
  useComparisonRecordQuery: () => ({ blockedReason: null }),
}));

function createEstimate(id: string, score: number): ComparisonReplayCostEstimateResponse {
  return { comparisonRecordId: id, comparisonType: "Saved comparison", format: "markdown",
    relativeCostBand: "medium", approximateRelativeScore: score };
}

describe("comparison replay cost estimates", () => {
  beforeEach(() => {
    estimate.mockReset();
    vi.useFakeTimers();
  });
  afterEach(() => vi.useRealTimers());

  it("keeps the newest estimate when the previous record responds last", async () => {
    const first = Promise.withResolvers<ComparisonReplayCostEstimateResponse>();
    const second = Promise.withResolvers<ComparisonReplayCostEstimateResponse>();
    estimate.mockReturnValueOnce(first.promise).mockReturnValueOnce(second.promise);
    render(<ArchitectureComparisonReplayCostSection />);
    act(() => vi.advanceTimersByTime(450));
    fireEvent.change(screen.getByLabelText("Comparison record"), { target: { value: "second" } });
    act(() => vi.advanceTimersByTime(450));
    expect(estimate.mock.calls.map(([id]) => id)).toEqual(["first", "second"]);

    await act(async () => second.resolve(createEstimate("second", 72)));
    expect(screen.getByText("(72 / 100)")).toBeInTheDocument();
    await act(async () => first.resolve(createEstimate("first", 15)));
    expect(screen.getByText("(72 / 100)")).toBeInTheDocument();
    expect(screen.queryByText("(15 / 100)")).not.toBeInTheDocument();
  });

  it("does not show a pending manual estimate after the record is cleared", async () => {
    const first = Promise.withResolvers<ComparisonReplayCostEstimateResponse>();
    estimate.mockReturnValueOnce(first.promise);
    render(<ArchitectureComparisonReplayCostSection />);
    fireEvent.click(screen.getByRole("button", { name: "Refresh cost estimate" }));
    expect(screen.getByRole("button", { name: "Estimating…" })).toBeDisabled();
    fireEvent.change(screen.getByLabelText("Comparison record"), { target: { value: "" } });
    await act(async () => first.resolve(createEstimate("first", 15)));
    expect(screen.queryByText("(15 / 100)")).not.toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Refresh cost estimate" })).toBeDisabled();
  });

  it("retains the manual busy indication until the latest same-input request settles", async () => {
    const manual = Promise.withResolvers<ComparisonReplayCostEstimateResponse>();
    const automatic = Promise.withResolvers<ComparisonReplayCostEstimateResponse>();
    estimate.mockReturnValueOnce(manual.promise).mockReturnValueOnce(automatic.promise);
    render(<ArchitectureComparisonReplayCostSection />);
    fireEvent.click(screen.getByRole("button", { name: "Refresh cost estimate" }));
    act(() => vi.advanceTimersByTime(450));
    await act(async () => manual.resolve(createEstimate("first", 15)));
    expect(screen.getByRole("button", { name: "Estimating…" })).toBeDisabled();
    expect(screen.queryByText("(15 / 100)")).not.toBeInTheDocument();
    await act(async () => automatic.resolve(createEstimate("first", 72)));
    expect(screen.getByText("(72 / 100)")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Refresh cost estimate" })).toBeEnabled();
  });
});
