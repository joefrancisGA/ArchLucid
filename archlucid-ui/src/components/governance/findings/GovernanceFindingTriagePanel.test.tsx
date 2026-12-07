import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import type { GovernanceFindingQueueRow } from "@/app/(operator)/governance/findings/governance-finding-queue-row";
import { GovernanceFindingTriagePanel } from "@/components/governance/findings/GovernanceFindingTriagePanel";

const row = {
  findingId: "finding-1",
  runId: "run-1",
  runLabel: "September review",
  manifestId: "manifest-1",
  title: "Encryption gap",
  severity: "High",
  category: "Security",
  status: "Open",
  recommended: "Enable encryption at rest.",
  recordKind: "finding",
  latestDisposition: null,
} as GovernanceFindingQueueRow;

describe("GovernanceFindingTriagePanel (ASPECTS-FE-D-45854)", () => {
  it("exposes triage position in a polite live region", () => {
    render(
      <GovernanceFindingTriagePanel
        open
        row={row}
        activeIndex={1}
        totalCount={4}
        buyerPolishedShell={false}
        canGoPrevious
        canGoNext
        onOpenChange={vi.fn()}
        onPrevious={vi.fn()}
        onNext={vi.fn()}
      />,
    );

    const position = screen.getByTestId("governance-finding-triage-position");

    expect(position).toHaveAttribute("aria-live", "polite");
    expect(position).toHaveTextContent("2 of 4");
  });
});