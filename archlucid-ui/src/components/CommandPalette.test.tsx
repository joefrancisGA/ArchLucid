import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { act, fireEvent, render as renderWithProviders, screen, waitFor } from "@testing-library/react";
import { useState, type ReactElement } from "react";
import { beforeAll, beforeEach, describe, expect, it, vi } from "vitest";

import { CommandPalette, palettePressUsesPaletteModifier } from "@/components/CommandPalette";
import {
  COMMAND_PALETTE_ARIA_KEYSHORTCUTS,
  COMMAND_PALETTE_DISPLAY_SHORTCUT,
} from "@/lib/keyboard-shortcut-display";

import { Dialog, DialogContent, DialogDescription, DialogTitle } from "@/components/ui/dialog";
import { useCommandPaletteChunkPreload } from "@/hooks/use-command-palette-chunk-preload";
import { requestCommandPaletteOpen } from "@/lib/command-palette-open-intent";

const mockPush = vi.fn();
const mockReplace = vi.fn();
const commitHrefIfChanged = vi.hoisted(() => vi.fn(() => false));

vi.mock("@/lib/navigation/replace-if-href-changed", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/lib/navigation/replace-if-href-changed")>();

  return {
    ...actual,
    commitHrefIfChanged,
  };
});

vi.mock("next/navigation", () => ({
  useRouter: () => ({ push: mockPush, replace: mockReplace }),
  usePathname: () => "/",
  useSearchParams: () => new URLSearchParams(),
}));

vi.mock("@/components/WorkspaceModeProvider", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/components/WorkspaceModeProvider")>();
  const workspace = {
    mode: "guided" as const,
    mounted: true,
    accountSyncState: "synced" as const,
    isWorkingMode: false,
    setAndPersist: vi.fn(),
  };

  return {
    ...actual,
    useWorkspaceMode: () => workspace,
    useWorkspaceModeOrDefault: () => workspace.mode,
  };
});

vi.mock("@/components/WorkspaceActiveRunContext", () => ({
  useWorkspaceActiveRun: () => null,
}));

vi.mock("@/components/operator/OperatorNavAuthorityProvider", async () => {
  const { createOperatorNavAuthorityVitestMock } = await import(
    "@/testing/operator-nav-authority-vitest-mock"
  );

  return createOperatorNavAuthorityVitestMock({
    callerAuthorityRank: 3,
    hasCommittedArchitectureReview: false,
  });
});

vi.mock("@/lib/demo-ui-env", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/lib/demo-ui-env")>();

  return {
    ...actual,
    isBuyerPolishedOperatorShellEnv: () => false,
  };
});

vi.mock("@/hooks/useProductionDeskChrome", () => ({
  useProductionDeskChrome: () => false,
  useProductionEvalChrome: () => true,
}));

vi.mock("@/lib/operator/operator-static-demo", () => ({
  isStaticDemoPayloadFallbackEnabled: () => false,
}));

function render(palette: ReactElement) {
  const client = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  return renderWithProviders(<QueryClientProvider client={client}>{palette}</QueryClientProvider>);
}

describe("CommandPalette", () => {
  beforeAll(() => {
    globalThis.ResizeObserver = class {
      observe(): void {}
      unobserve(): void {}
      disconnect(): void {}
    } as unknown as typeof ResizeObserver;
  });

  beforeEach(() => {
    mockPush.mockClear();
    mockReplace.mockClear();
    commitHrefIfChanged.mockClear();
    window.history.replaceState(null, "", "/administration/users");
  });

  it("shows Ctrl+K on the trigger and never the macOS command symbol", () => {
    render(<CommandPalette showTrigger />);

    expect(screen.getByText(COMMAND_PALETTE_DISPLAY_SHORTCUT)).toBeInTheDocument();
    expect(screen.queryByText(/⌘/)).toBeNull();
  });

  it("exposes Control+K via aria-keyshortcuts without embedding the combo in aria-label", () => {
    render(<CommandPalette showTrigger />);

    const trigger = screen.getByRole("button", { name: "Open command palette" });

    expect(trigger).toHaveAttribute("aria-keyshortcuts", COMMAND_PALETTE_ARIA_KEYSHORTCUTS);
    expect(trigger.getAttribute("aria-label")).not.toMatch(/Ctrl|⌘/);
  });

  it("opens the dialog when the trigger is clicked", () => {
    render(<CommandPalette showTrigger />);

    fireEvent.click(screen.getByRole("button", { name: "Open command palette" }));

    expect(screen.getByRole("dialog")).toBeInTheDocument();
  });

  it("does not render a visible trigger by default", () => {
    render(<CommandPalette />);

    expect(screen.queryByRole("button", { name: "Open command palette" })).toBeNull();
  });

  it("does not commit href churn when the palette mounts closed", async () => {
    render(<CommandPalette />);

    await waitFor(() => {
      expect(commitHrefIfChanged).not.toHaveBeenCalled();
    });
  });

  it("does not commit href churn when popstate matches the closed palette", async () => {
    render(<CommandPalette />);
    commitHrefIfChanged.mockClear();

    fireEvent.popState(window);

    await waitFor(() => {
      expect(commitHrefIfChanged).not.toHaveBeenCalled();
    });
  });

  it("does not reopen a dismissed palette when it remounts after an open request", () => {
    const mounted = render(<CommandPalette />);
    act(() => requestCommandPaletteOpen("architecture"));
    expect(screen.getByRole("dialog")).toBeInTheDocument();

    fireEvent.keyDown(window, { key: "k", ctrlKey: true, bubbles: true });
    expect(screen.queryByRole("dialog")).toBeNull();
    mounted.unmount();

    render(<CommandPalette />);
    expect(screen.queryByRole("dialog")).toBeNull();
  });

  it("toggles the dialog on Ctrl+K", () => {
    render(<CommandPalette />);

    fireEvent.keyDown(window, { key: "k", ctrlKey: true, bubbles: true });

    expect(screen.getByRole("dialog")).toBeInTheDocument();
  });

  it("hands the shortcut from the cold shell to the mounted palette", () => {
    function DeferredShell() {
      const [mounted, setMounted] = useState(false);
      useCommandPaletteChunkPreload();
      return (
        <>
          <button type="button" onClick={() => setMounted(true)}>Mount palette</button>
          {mounted ? <CommandPalette /> : null}
        </>
      );
    }

    render(<DeferredShell />);
    fireEvent.keyDown(window, { key: "k", ctrlKey: true });
    expect(screen.queryByRole("dialog")).toBeNull();

    fireEvent.click(screen.getByRole("button", { name: "Mount palette" }));
    expect(screen.getByRole("dialog")).toBeInTheDocument();

    fireEvent.keyDown(window, { key: "k", ctrlKey: true });
    expect(screen.queryByRole("dialog")).toBeNull();
  });

  it("does not undo a focused search input's consumed Ctrl+K open request", () => {
    render(<><input aria-label="Local search" onKeyDown={(event) => {
      event.preventDefault();
      requestCommandPaletteOpen("architecture");
    }} /><CommandPalette /></>);
    fireEvent.keyDown(screen.getByRole("textbox", { name: "Local search" }), { key: "k", ctrlKey: true });
    expect(screen.getByRole("dialog")).toBeInTheDocument();
  });

  it("does not toggle again while Ctrl+K is held", () => {
    render(<CommandPalette />);
    fireEvent.keyDown(window, { key: "k", ctrlKey: true });
    fireEvent.keyDown(window, { key: "k", ctrlKey: true, repeat: true });
    expect(screen.getByRole("dialog")).toBeInTheDocument();
  });

  it.each([{ shiftKey: true }, { altKey: true }, { metaKey: true }])(
    "does not claim Ctrl+K with additional modifiers %j",
    (modifiers) => {
      render(<CommandPalette />);
      expect(fireEvent.keyDown(window, { key: "k", ctrlKey: true, ...modifiers })).toBe(true);
      expect(screen.queryByRole("dialog")).toBeNull();
    },
  );

  it("does not open over a focused dialog", () => {
    render(
      <>
        <CommandPalette />
        <Dialog defaultOpen>
          <DialogContent>
            <DialogTitle>Review confirmation</DialogTitle>
            <DialogDescription>Check the pending change.</DialogDescription>
            <button type="button">Cancel pending change</button>
          </DialogContent>
        </Dialog>
      </>,
    );
    const localAction = screen.getByRole("button", { name: "Cancel pending change" });
    localAction.focus();
    expect(fireEvent.keyDown(localAction, { key: "k", ctrlKey: true })).toBe(true);
    expect(screen.queryByPlaceholderText("Search pages or paste a review ID…")).toBeNull();
    expect(localAction).toHaveFocus();
  });

  it("closes the palette with Ctrl+K from its focused search input", () => {
    render(<CommandPalette />);
    fireEvent.keyDown(window, { key: "k", ctrlKey: true });
    const search = screen.getByRole("combobox");
    search.focus();

    fireEvent.keyDown(search, { key: "k", ctrlKey: true });

    expect(screen.queryByRole("dialog")).toBeNull();
  });

  it("toggles the dialog on metaKey+K for macOS parity", () => {
    render(<CommandPalette />);

    fireEvent.keyDown(window, { key: "k", metaKey: true, bubbles: true });

    expect(screen.getByRole("dialog")).toBeInTheDocument();
  });

  it("ignores keydown events with an undefined key without throwing", () => {
    render(<CommandPalette />);

    expect(() => {
      fireEvent.keyDown(window, { key: undefined, ctrlKey: true, bubbles: true });
    }).not.toThrow();

    expect(screen.queryByRole("dialog")).toBeNull();
  });

  it("opens while a text field has focus, so the header search box is not a dead end", () => {
    render(<CommandPalette />);

    const searchBox = document.createElement("input");
    document.body.append(searchBox);
    searchBox.focus();

    fireEvent.keyDown(searchBox, { key: "k", ctrlKey: true, bubbles: true });

    expect(screen.getByRole("dialog")).toBeInTheDocument();

    searchBox.remove();
  });
});

describe("palettePressUsesPaletteModifier", () => {
  function withUserAgent(userAgent: string, assert: () => void): void {
    const original = Object.getOwnPropertyDescriptor(navigator, "userAgent");
    Object.defineProperty(navigator, "userAgent", { value: userAgent, configurable: true });

    try {
      assert();
    } finally {
      if (original !== undefined) {
        Object.defineProperty(navigator, "userAgent", original);
      }
    }
  }

  it("ignores an unmodified K so typing never opens the palette", () => {
    expect(palettePressUsesPaletteModifier({ ctrlKey: false, metaKey: false }, null)).toBe(false);
  });

  it("accepts either modifier outside a text field", () => {
    expect(palettePressUsesPaletteModifier({ ctrlKey: true, metaKey: false }, null)).toBe(true);
    expect(palettePressUsesPaletteModifier({ ctrlKey: false, metaKey: true }, null)).toBe(true);
  });

  it("accepts Ctrl+K inside a text field on non-Apple platforms", () => {
    withUserAgent("Mozilla/5.0 (Windows NT 10.0; Win64; x64)", () => {
      expect(palettePressUsesPaletteModifier({ ctrlKey: true, metaKey: false }, document.createElement("input"))).toBe(
        true,
      );
    });
  });

  it("leaves Ctrl+K to the field on Apple platforms, where it is kill-to-end-of-line", () => {
    withUserAgent("Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7)", () => {
      const field = document.createElement("textarea");

      expect(palettePressUsesPaletteModifier({ ctrlKey: true, metaKey: false }, field)).toBe(false);
      expect(palettePressUsesPaletteModifier({ ctrlKey: false, metaKey: true }, field)).toBe(true);
    });
  });
});
