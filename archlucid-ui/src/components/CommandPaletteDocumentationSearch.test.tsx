import { createEvent, fireEvent, render, screen, waitFor } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { Command, CommandInput, CommandList } from "@/components/ui/command";
import { CommandPaletteDocumentationSearch } from "./CommandPaletteDocumentationSearch";

function renderDocumentationCommands() {
  const navigate = vi.fn();
  render(
    <Command>
      <CommandInput aria-label="Search commands" />
      <CommandList>
        <CommandPaletteDocumentationSearch buyerPolishedShell={false} onNavigate={navigate} />
      </CommandList>
    </Command>,
  );
  const link = screen.getAllByRole<HTMLAnchorElement>("link")[0]!;
  const href = link.getAttribute("href");
  expect(href).toMatch(/^\/help\//);
  return { navigate, link, href };
}

describe("documentation commands", () => {
  it.each(["ctrlKey", "metaKey", "shiftKey", "altKey"] as const)(
    "leaves %s clicks to the browser without navigating the current tab",
    (modifier) => {
      const { navigate, link } = renderDocumentationCommands();
      const click = createEvent.click(link, { [modifier]: true });

      fireEvent(link, click);

      expect(navigate).not.toHaveBeenCalled();
      expect(click.defaultPrevented).toBe(false);
    },
  );

  it("routes an ordinary click once through the palette", () => {
    const { navigate, link, href } = renderDocumentationCommands();
    const click = createEvent.click(link);

    fireEvent(link, click);

    expect(navigate).toHaveBeenCalledExactlyOnceWith(href);
    expect(click.defaultPrevented).toBe(true);
  });

  it("routes Enter on the selected command through the palette", async () => {
    const { navigate, link, href } = renderDocumentationCommands();
    const item = link.closest("[role=option]");
    await waitFor(() => expect(item).toHaveAttribute("aria-selected", "true"));

    fireEvent.keyDown(screen.getByRole("combobox"), { key: "Enter" });

    expect(navigate).toHaveBeenCalledExactlyOnceWith(href);
  });
});
