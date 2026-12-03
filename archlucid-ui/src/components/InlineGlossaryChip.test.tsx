import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import type { ReactElement } from "react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { TooltipProvider } from "@/components/ui/tooltip";
import { InlineGlossaryChip } from "@/components/InlineGlossaryChip";
import {
  getGoldenPathGlossaryNoun,
  goldenPathGlossarySeenStorageKey,
} from "@/lib/golden-path-glossary-nouns";

vi.mock("next/link", () => ({
  default: ({ href, children }: { href: string; children: React.ReactNode }) => <a href={href}>{children}</a>,
}));

function renderWithTooltip(ui: ReactElement): ReturnType<typeof render> {
  return render(<TooltipProvider delayDuration={0}>{ui}</TooltipProvider>);
}

describe("InlineGlossaryChip", () => {
  beforeEach(() => {
    localStorage.clear();
  });

  it("shows the customer-glossary definition in a tooltip on hover", async () => {
    const entry = getGoldenPathGlossaryNoun("sealed-review-record");

    renderWithTooltip(
      <InlineGlossaryChip nounId="sealed-review-record" pulseOnFirstEncounter={false}>
        Finalized review record
      </InlineGlossaryChip>,
    );

    fireEvent.pointerMove(screen.getByText("Finalized review record"));

    const tooltip = await screen.findByRole("tooltip");
    expect(tooltip).toHaveTextContent(entry.definition);
    expect(tooltip).toHaveTextContent("Open glossary →");
    expect(tooltip.querySelector('a[href="/help/glossary#term-sealed-review-record"]')).not.toBeNull();
  });

  it("persists seen state in localStorage when the tooltip opens", async () => {
    renderWithTooltip(
      <InlineGlossaryChip nounId="evidence-trail" pulseOnFirstEncounter={false}>
        evidence trail
      </InlineGlossaryChip>,
    );

    fireEvent.pointerMove(screen.getByText("evidence trail"));

    await waitFor(() => {
      expect(localStorage.getItem(goldenPathGlossarySeenStorageKey("evidence-trail"))).toBe("1");
    });
  });

  it("stops an active first-encounter pulse when the mounted chip opts out", () => {
    const renderChip = (pulse: boolean) => (
      <TooltipProvider delayDuration={0}>
        <InlineGlossaryChip nounId="evidence-trail" pulseOnFirstEncounter={pulse}>
          evidence trail
        </InlineGlossaryChip>
      </TooltipProvider>
    );

    const { rerender } = render(renderChip(true));
    const chip = screen.getByText("evidence trail");
    expect(chip).toHaveClass("motion-safe:animate-pulse");

    rerender(renderChip(false));

    expect(chip).not.toHaveClass("motion-safe:animate-pulse");
  });

  it("clears the previous noun's pulse when switching to a seen term", () => {
    localStorage.setItem(goldenPathGlossarySeenStorageKey("sealed-review-record"), "1");

    const { rerender } = renderWithTooltip(
      <InlineGlossaryChip nounId="evidence-trail">term</InlineGlossaryChip>,
    );
    expect(screen.getByText("term")).toHaveClass("motion-safe:animate-pulse");

    rerender(
      <TooltipProvider delayDuration={0}>
        <InlineGlossaryChip nounId="sealed-review-record">term</InlineGlossaryChip>
      </TooltipProvider>,
    );

    expect(screen.getByText("term")).not.toHaveClass("motion-safe:animate-pulse");
  });
});
