import { act, fireEvent, render, screen } from "@testing-library/react";
import type { ReactElement } from "react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import { GLOSSARY_DEFINITIONS } from "@/lib/glossary-definitions";
import { GLOSSARY_TERMS } from "@/lib/glossary-terms";
import { getGoldenPathGlossaryNoun } from "@/lib/golden-path-glossary-nouns";

import { GlossaryTerm } from "./GlossaryTerm";
import { GlossaryTooltip } from "./GlossaryTooltip";
import { InlineGlossaryChip } from "./InlineGlossaryChip";
import { TooltipProvider } from "./ui/tooltip";

function withTooltip(child: ReactElement) {
  return <TooltipProvider delayDuration={0}>{child}</TooltipProvider>;
}

describe("glossary interaction", () => {
  beforeEach(() => {
    window.sessionStorage.clear();
    window.localStorage.clear();
  });

  afterEach(() => vi.restoreAllMocks());

  it("keeps the glossary tooltip available when sessionStorage cannot be read", async () => {
    vi.spyOn(window, "sessionStorage", "get").mockImplementationOnce(() => {
      throw new DOMException("Session storage not available", "SecurityError");
    });
    render(withTooltip(<GlossaryTooltip termKey="golden_manifest">manifest term</GlossaryTooltip>));

    fireEvent.pointerMove(screen.getByText("manifest term"));
    expect(await screen.findByRole("tooltip")).toHaveTextContent(GLOSSARY_TERMS.golden_manifest.definition);
  });

  it("keeps the core glossary definition available when sessionStorage cannot be written", async () => {
    vi.spyOn(Storage.prototype, "setItem").mockImplementationOnce(() => {
      throw new DOMException("Session storage not available", "QuotaExceededError");
    });
    render(withTooltip(<GlossaryTerm termId="replay">replay term</GlossaryTerm>));

    fireEvent.pointerMove(screen.getByText("replay term"));
    expect(await screen.findByRole("tooltip")).toHaveTextContent(GLOSSARY_DEFINITIONS.replay.shortDefinition);
  });

  it("clears an active first-session pulse when the mounted term opts out", () => {
    function tooltip(enabled: boolean) {
      return withTooltip(
        <GlossaryTooltip termKey="golden_manifest" pulseOnFirstSession={enabled}>manifest term</GlossaryTooltip>,
      );
    }

    const { rerender } = render(tooltip(true));
    const trigger = screen.getByText("manifest term");
    expect(trigger).toHaveClass("motion-safe:animate-pulse");
    expect(window.sessionStorage.getItem("glossary-seen-golden_manifest")).toBe("1");

    rerender(tooltip(false));
    expect(trigger).not.toHaveClass("motion-safe:animate-pulse");
  });

  it.each([
    {
      label: "core glossary",
      element: <GlossaryTerm termId="replay" pulseOnFirstSession={false}>glossary trigger</GlossaryTerm>,
      definition: GLOSSARY_DEFINITIONS.replay.shortDefinition,
    },
    {
      label: "inline glossary",
      element: <InlineGlossaryChip nounId="evidence-trail" pulseOnFirstEncounter={false}>glossary trigger</InlineGlossaryChip>,
      definition: getGoldenPathGlossaryNoun("evidence-trail").definition,
    },
  ])("can reach the short $label definition from keyboard focus", async ({ element, definition }) => {
    render(withTooltip(element));
    const trigger = screen.getByText("glossary trigger");

    expect(trigger.tabIndex).toBe(0);
    act(() => trigger.focus());

    expect(trigger).toHaveFocus();
    expect(await screen.findByRole("tooltip")).toHaveTextContent(definition);
  });
});
