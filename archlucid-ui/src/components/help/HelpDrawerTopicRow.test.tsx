import { act, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { HelpDrawerTopicRow } from "@/components/help/HelpDrawerTopicRow";
import { focusHelpDrawerRow } from "@/components/help/help-drawer-list-keyboard";
import type { HelpSearchPanelTopic } from "@/lib/help/help-search-panel-catalog";

describe("HelpDrawerTopicRow (TB-734)", () => {
  it("shows no Documentation browse label when the slug is product-help (TB-1610)", () => {
    const topic: HelpSearchPanelTopic = {
      id: "admin-diagnostics",
      title: "Admin diagnostics",
      description: "Internal operations diagnostics.",
      keywords: ["diagnostics"],
      action: { kind: "route", href: "/help/admin-diagnostics", helpSlug: "admin-diagnostics" },
      adminOnly: true,
    };

    render(
      <HelpDrawerTopicRow
        topic={topic}
        isHighlighted={false}
        onActivate={vi.fn()}
        onHighlight={vi.fn()}
      />,
    );

    expect(screen.queryByTestId("help-drawer-browse-label")).toBeNull();
  });

  it("omits the Guide eyebrow for product-help slugs but keeps it in the accessible name", () => {
    const topic: HelpSearchPanelTopic = {
      id: "getting-started-help",
      title: "Getting started",
      description: "Learn how ArchLucid works.",
      keywords: ["start"],
      action: { kind: "route", href: "/help/getting-started", helpSlug: "getting-started" },
    };

    render(
      <HelpDrawerTopicRow
        topic={topic}
        isHighlighted={false}
        onActivate={vi.fn()}
        onHighlight={vi.fn()}
      />,
    );

    expect(screen.queryByTestId("help-drawer-browse-label")).toBeNull();
    expect(screen.getByRole("button")).toHaveAccessibleName(
      "Guide. Getting started. Learn how ArchLucid works.",
    );
  });

  it("highlights a topic when keyboard navigation focuses the row, without activating it", () => {
    const topic: HelpSearchPanelTopic = {
      id: "glossary",
      title: "Glossary",
      description: "Definitions used in ArchLucid.",
      keywords: ["glossary"],
      action: { kind: "route", href: "/help/glossary", helpSlug: "glossary" },
    };
    const onHighlight = vi.fn();
    const onActivate = vi.fn();

    const { container } = render(
      <ul>
        <HelpDrawerTopicRow
          topic={topic}
          isHighlighted={false}
          onActivate={onActivate}
          onHighlight={onHighlight}
        />
      </ul>,
    );

    act(() => focusHelpDrawerRow(container, "first"));

    expect(screen.getByRole("button", { name: /Glossary/ })).toHaveFocus();
    expect(onHighlight).toHaveBeenCalledTimes(1);

    // Assert *what* was highlighted so the test fails if the wrong row triggers the callback.
    const [highlightArg] = onHighlight.mock.calls[0] ?? [];
    if (typeof highlightArg === "string") {
      expect(highlightArg).toBe(topic.id);
    } else {
      expect(highlightArg).toEqual(expect.objectContaining({ id: topic.id }));
    }

    expect(onActivate).not.toHaveBeenCalled();
  });

  it("renders flat rows without per-row card elevation", () => {
    const topic: HelpSearchPanelTopic = {
      id: "glossary",
      title: "Glossary",
      description: "Definitions used in ArchLucid.",
      keywords: ["glossary"],
      action: { kind: "route", href: "/help/glossary", helpSlug: "glossary" },
    };

    render(
      <HelpDrawerTopicRow
        topic={topic}
        isHighlighted={false}
        onActivate={vi.fn()}
        onHighlight={vi.fn()}
      />,
    );

    expect(screen.getByRole("button").className).not.toContain("shadow-sm");
  });
});
