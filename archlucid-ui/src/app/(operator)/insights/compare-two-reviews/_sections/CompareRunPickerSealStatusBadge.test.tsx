import { describe, expect, it } from "vitest";
import { render, screen } from "@testing-library/react";

import { CompareRunPickerSealStatusBadge } from "@/app/(operator)/insights/compare-two-reviews/_sections/CompareRunPickerSealStatusBadge";
import { COMPARE_RUN_PICKER_SEAL_STATUS_SEALED_BADGE_LINE } from "@/lib/architecture/compare-run-picker-seal-status-sealed-badge-copy";
import type { RunSummary } from "@/types/authority";

describe("CompareRunPickerSealStatusBadge", () => {
  const complete = {
    runId: "run-1",
    projectId: "proj",
    createdUtc: "2026-01-01T00:00:00Z",
    authorityLifecyclePhase: "Complete",
  } satisfies RunSummary;

  it("shows sealed badge when pipeline complete and not blocked", () => {
    render(
      <CompareRunPickerSealStatusBadge
        runId="run-1"
        pickedSummary={complete}
        testId="compare-run-picker-seal-badge-left"
      />,
    );
    expect(screen.getByTestId("compare-run-picker-seal-badge-left")).toHaveTextContent(
      COMPARE_RUN_PICKER_SEAL_STATUS_SEALED_BADGE_LINE,
    );
  });

  it("returns null when pickedSummary.runId does not match runId prop", () => {
    render(
      <CompareRunPickerSealStatusBadge
        runId="run-2"
        pickedSummary={complete}
        testId="compare-run-picker-seal-badge-left"
      />,
    );

    expect(screen.queryByTestId("compare-run-picker-seal-badge-left")).toBeNull();
  });

  it('shows "Not sealed" when pipeline is not Complete', () => {
    const notComplete = {
      ...complete,
      authorityLifecyclePhase: "InProgress",
    } as unknown as RunSummary;

    render(
      <CompareRunPickerSealStatusBadge
        runId="run-1"
        pickedSummary={notComplete}
        testId="compare-run-picker-seal-badge-left"
      />,
    );

    expect(screen.getByTestId("compare-run-picker-seal-badge-left")).toHaveTextContent("Not sealed");
  });

  it('treats summaryBlockedReason as unsealed (shows "Not sealed")', () => {
    const blocked = {
      ...complete,
      summaryBlockedReason: "SomeBlockedReason",
    } as unknown as RunSummary;

    render(
      <CompareRunPickerSealStatusBadge
        runId="run-1"
        pickedSummary={blocked}
        testId="compare-run-picker-seal-badge-left"
      />,
    );

    expect(screen.getByTestId("compare-run-picker-seal-badge-left")).toHaveTextContent("Not sealed");
  });
});
