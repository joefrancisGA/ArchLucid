import { describe, expect, it } from "vitest";

import {
  COMMAND_PALETTE_ARIA_KEYSHORTCUTS,
  COMMAND_PALETTE_DISPLAY_SHORTCUT,
  GLOBAL_SEARCH_ARIA_LABEL,
  GLOBAL_SEARCH_PLACEHOLDER,
  OPERATOR_HELP_ARIA_KEYSHORTCUTS,
  OPERATOR_HELP_ARIA_LABEL,
  resolveOperatorHelpAriaLabel,
  resolveOperatorHelpTriggerLabel,
  commandPaletteOpenAriaLabel,
  commandPaletteTooltipLine,
  globalSearchInputTitle,
  resolveCommandPaletteDisplayShortcut,
} from "@/lib/keyboard-shortcut-display";
import { GLOBAL_FIND_PAGE_SEARCH } from "@/lib/search-surface-disambiguation";

describe("keyboard-shortcut-display", () => {
  it("uses Ctrl text for visible palette shortcut labels", () => {
    expect(COMMAND_PALETTE_DISPLAY_SHORTCUT).toBe("Ctrl+K");
    expect(COMMAND_PALETTE_DISPLAY_SHORTCUT).not.toContain("⌘");
  });

  it("uses Control+K and Meta+K for aria-keyshortcuts", () => {
    expect(COMMAND_PALETTE_ARIA_KEYSHORTCUTS).toBe("Control+K Meta+K");
  });

  it("exposes global find-a-page placeholder and tooltip title (TB-2196)", () => {
    expect(GLOBAL_SEARCH_PLACEHOLDER).toBe(GLOBAL_FIND_PAGE_SEARCH.placeholder);
    expect(GLOBAL_SEARCH_ARIA_LABEL).toBe(GLOBAL_FIND_PAGE_SEARCH.ariaLabel);
    expect(globalSearchInputTitle()).toContain(GLOBAL_FIND_PAGE_SEARCH.helper);
    expect(globalSearchInputTitle()).toContain(resolveCommandPaletteDisplayShortcut());
  });

  it("builds tooltip lines with Ctrl+K only", () => {
    expect(commandPaletteTooltipLine("Search pages")).toBe("Search pages — Ctrl+K.");
    expect(commandPaletteTooltipLine("Search reviews")).not.toContain("⌘");
  });

  it("keeps palette aria labels without a visible shortcut chip unchanged", () => {
    expect(commandPaletteOpenAriaLabel("Open command palette")).toBe("Open command palette");
  });

  it("includes the visible shortcut chip text in palette aria labels when provided", () => {
    expect(commandPaletteOpenAriaLabel("Open command palette", "Ctrl+K")).toBe("Open command palette, Ctrl+K");
    expect(commandPaletteOpenAriaLabel("Open command palette", "Cmd+K")).toBe("Open command palette, Cmd+K");
  });

  it("exposes operator help aria label and shortcuts", () => {
    expect(OPERATOR_HELP_ARIA_LABEL).toBe("Help & Support (F1)");
    expect(resolveOperatorHelpTriggerLabel("architecture")).toBe("Help & Support");
    expect(resolveOperatorHelpAriaLabel("security")).toBe("Help (F1)");
    expect(OPERATOR_HELP_ARIA_KEYSHORTCUTS).toContain("F1");
  });
});
