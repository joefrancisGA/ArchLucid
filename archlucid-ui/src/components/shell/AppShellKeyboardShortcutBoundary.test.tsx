import { act, fireEvent, render, screen } from "@testing-library/react";
import { useState, type ReactNode } from "react";
import { describe, expect, it, vi } from "vitest";

import { AppShellKeyboardShortcutBoundary } from "./AppShellKeyboardShortcutBoundary";

const loadDeferred = vi.hoisted(() => vi.fn());

vi.mock("@/lib/import-deferred-chunk-with-retry", () => ({
  importDeferredChunkWithRetry: loadDeferred,
}));

const reportError = vi.hoisted(() => vi.fn());
vi.mock("@/lib/error-telemetry", () => ({ reportClientError: reportError }));

describe("AppShellKeyboardShortcutBoundary", () => {
  it("keeps the workspace available and reports a failed optional help load", async () => {
    const deferred = Promise.withResolvers<never>();
    loadDeferred.mockReturnValueOnce(deferred.promise);
    render(
      <AppShellKeyboardShortcutBoundary>
        <input aria-label="Unsaved draft" defaultValue="In progress" />
      </AppShellKeyboardShortcutBoundary>,
    );
    const draft = screen.getByRole("textbox", { name: "Unsaved draft" });
    draft.focus();
    const failure = new Error("Loading chunk keyboard-help failed");
    await act(async () => deferred.reject(failure));
    expect(reportError).toHaveBeenCalledWith(failure, { source: "keyboard-shortcut-help-chunk" });
    expect(draft).toHaveValue("In progress");
    expect(draft).toHaveFocus();
  });

  it("preserves workspace state and focus when the keyboard help module loads", async () => {
    const onHelpRequested = vi.fn();
    function KeyboardHelp(props: { children: ReactNode; onHelpRequested?: () => void }) {
      return (
        <>
          {props.children}
          <button type="button" onClick={props.onHelpRequested}>Open help</button>
        </>
      );
    }

    const deferred = Promise.withResolvers<{ KeyboardShortcutProvider: typeof KeyboardHelp }>();
    loadDeferred.mockReturnValueOnce(deferred.promise);

    function Workspace() {
      const [draft, setDraft] = useState("");
      return <input aria-label="Unsaved draft" value={draft} onChange={(event) => setDraft(event.target.value)} />;
    }

    render(
      <AppShellKeyboardShortcutBoundary onHelpRequested={onHelpRequested}>
        <Workspace />
      </AppShellKeyboardShortcutBoundary>,
    );

    const input = screen.getByRole("textbox", { name: "Unsaved draft" });
    act(() => input.focus());
    fireEvent.change(input, { target: { value: "Keep these edits" } });
    expect(screen.queryByRole("button", { name: "Open help" })).not.toBeInTheDocument();

    await act(async () => deferred.resolve({ KeyboardShortcutProvider: KeyboardHelp }));

    expect(screen.getByRole("textbox", { name: "Unsaved draft" })).toBe(input);
    expect(input).toHaveValue("Keep these edits");
    expect(input).toHaveFocus();
    fireEvent.click(screen.getByRole("button", { name: "Open help" }));
    expect(onHelpRequested).toHaveBeenCalledOnce();
  });
});
