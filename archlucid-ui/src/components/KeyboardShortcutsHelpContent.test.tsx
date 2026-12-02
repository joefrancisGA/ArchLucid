import { fireEvent, render, screen, within } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

vi.mock("next/navigation", () => ({
  usePathname: () => "/help",
  useSearchParams: () => new URLSearchParams(),
  useRouter: () => ({ replace: vi.fn() }),
}));

const workspaceModeMocks = vi.hoisted(() => ({
  isWorkingMode: false,
}));

vi.mock("@/components/WorkspaceModeProvider", () => ({
  useWorkspaceMode: () => ({ isWorkingMode: workspaceModeMocks.isWorkingMode }),
}));

import { KeyboardShortcutsTabContent, matchesShortcutQuery } from "@/components/KeyboardShortcutsHelpContent";
import { SHELL_COMMAND_SHORTCUTS } from "@/lib/shortcut-registry";

describe("KeyboardShortcutsTabContent", () => {
  it("documents the command palette without a disclosure the reader has to open", () => {
    render(<KeyboardShortcutsTabContent />);

    const paletteTable = screen.getByRole("table", { name: "Command palette" });

    expect(paletteTable).toBeInTheDocument();
    expect(paletteTable).toHaveTextContent("Ctrl");
    expect(paletteTable).toHaveTextContent("K");
  });

  it("renders the palette section before the navigation shortcuts", () => {
    render(<KeyboardShortcutsTabContent />);

    const captions = screen.getAllByRole("table").map((table) => table.getAttribute("aria-label"));

    expect(captions[0]).toBe("Command palette");
    expect(captions).toContain("Common");
  });

  it("documents page shortcuts in the Help surface", () => {
    render(<KeyboardShortcutsTabContent />);

    fireEvent.click(screen.getByRole("button", { name: "Show page shortcuts" }));

    expect(screen.getByRole("table", { name: "Extract & upload" })).toBeInTheDocument();
    expect(screen.getByRole("table", { name: "Terraform mapping" })).toBeInTheDocument();
  });

  it("lists architecture desk shortcuts before navigation when Working mode is active (AO-43)", () => {
    workspaceModeMocks.isWorkingMode = true;

    render(<KeyboardShortcutsTabContent />);

    const captions = screen.getAllByRole("table").map((table) => table.getAttribute("aria-label"));
    const architectureDeskIndex = captions.indexOf("Architecture desk (Working)");
    const nestedJobIndex = captions.indexOf("Nested job work (Working)");
    const commonIndex = captions.indexOf("Common");

    expect(architectureDeskIndex).toBeGreaterThan(-1);
    expect(nestedJobIndex).toBeGreaterThan(-1);
    expect(commonIndex).toBeGreaterThan(-1);
    expect(architectureDeskIndex).toBeLessThan(commonIndex);
    expect(nestedJobIndex).toBeLessThan(commonIndex);

    const deskWorkTable = screen.getByRole("table", { name: "Architecture desk (Working)" });

    expect(deskWorkTable).toHaveTextContent("Start review");
    expect(deskWorkTable).toHaveTextContent("resume in-flight review");
    expect(deskWorkTable).toHaveTextContent("Alt");
    expect(deskWorkTable).toHaveTextContent("Shift");
    expect(deskWorkTable).toHaveTextContent("R");

    workspaceModeMocks.isWorkingMode = false;
  });

  it("keeps both context-specific Save Draft rows without duplicate React keys", () => {
    const consoleError = vi.spyOn(console, "error");
    consoleError.mockImplementation(() => {});
    workspaceModeMocks.isWorkingMode = true;

    try {
      render(<KeyboardShortcutsTabContent />);
      const table = within(screen.getByRole("table", { name: "Nested job work (Working)" }));

      expect(table.getByText(/draft editor control is available on the desk/i)).toBeInTheDocument();
      expect(table.getByText(/review workbench when a architecture draft editor is open/i)).toBeInTheDocument();
      const duplicateKeyWarnings = consoleError.mock.calls.filter(
        (args) => args.some((arg) => String(arg).includes("same key"))
          && args.some((arg) => String(arg).includes("ctrl+shift+s")),
      );
      expect(duplicateKeyWarnings).toHaveLength(0);
    } finally {
      workspaceModeMocks.isWorkingMode = false;
      consoleError.mockRestore();
    }
  });

  it("matches the palette row from a plain-language query", () => {
    const palette = SHELL_COMMAND_SHORTCUTS[0];

    expect(matchesShortcutQuery("palette", palette.description, palette.key)).toBe(true);
    expect(matchesShortcutQuery("ctrl", palette.description, palette.key)).toBe(true);
  });
});
