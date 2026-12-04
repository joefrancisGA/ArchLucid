import { fireEvent, renderHook } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";

import { useKeyboardShortcuts } from "./useKeyboardShortcuts";

describe("useKeyboardShortcuts", () => {
  afterEach(() => {
    document.body.replaceChildren();
    vi.restoreAllMocks();
  });

  it.each([{ isComposing: true }, { repeat: true }])("ignores non-discrete hotkey events %j", (flags) => {
    const handler = vi.fn();
    renderHook(() => useKeyboardShortcuts({ f: { handler, description: "Preferences" } }));
    expect(fireEvent.keyDown(window, { key: "f", ...flags })).toBe(true);
    expect(handler).not.toHaveBeenCalled();
  });

  it("does not run a global shortcut after a nested control consumes it", () => {
    const handler = vi.fn();
    renderHook(() => useKeyboardShortcuts({ f: { handler, description: "Preferences" } }));
    const button = document.createElement("button");
    document.body.appendChild(button);
    button.addEventListener("keydown", (event) => event.preventDefault());
    fireEvent.keyDown(button, { key: "f" });
    expect(handler).not.toHaveBeenCalled();
  });

  it.each(["dialog", "alertdialog"])("does not run page commands from inside a %s", (role) => {
    const handler = vi.fn();
    renderHook(() => useKeyboardShortcuts({
      "ctrl+s": { handler, description: "Save", allowInInput: true },
    }));
    const dialog = document.createElement("section");
    dialog.setAttribute("role", role);
    const input = document.createElement("input");
    dialog.append(input);
    document.body.append(dialog);

    input.focus();
    expect(fireEvent.keyDown(input, { key: "s", ctrlKey: true })).toBe(true);
    expect(handler).not.toHaveBeenCalled();

    document.body.append(input);
    input.focus();
    expect(fireEvent.keyDown(input, { key: "s", ctrlKey: true })).toBe(false);
    expect(handler).toHaveBeenCalledTimes(1);
  });

  it("preserves repeat for modified navigation commands", () => {
    const handler = vi.fn();
    renderHook(() => useKeyboardShortcuts({ "alt+j": { handler, description: "Next finding" } }));
    fireEvent.keyDown(window, { key: "j", altKey: true, repeat: true });
    expect(handler).toHaveBeenCalledTimes(1);
  });

  it("invokes the handler when Alt+N is pressed", () => {
    const handler = vi.fn();

    renderHook(() =>
      useKeyboardShortcuts({
        "alt+n": { handler, description: "New request" },
      }),
    );

    fireEvent.keyDown(window, { key: "n", altKey: true });

    expect(handler).toHaveBeenCalledTimes(1);
  });

  it("does not invoke the handler for Alt+N when focus is in an input", () => {
    const handler = vi.fn();

    renderHook(() =>
      useKeyboardShortcuts({
        "alt+n": { handler, description: "New request" },
      }),
    );

    const input = document.createElement("input");
    document.body.appendChild(input);
    input.focus();
    fireEvent.keyDown(input, { key: "n", altKey: true, bubbles: true });

    expect(handler).not.toHaveBeenCalled();
  });

  it("invokes the handler in an input when allowInInput is true", () => {
    const handler = vi.fn();

    renderHook(() =>
      useKeyboardShortcuts({
        "alt+n": { handler, description: "New request", allowInInput: true },
      }),
    );

    const input = document.createElement("input");
    document.body.appendChild(input);
    input.focus();
    fireEvent.keyDown(input, { key: "n", altKey: true, bubbles: true });

    expect(handler).toHaveBeenCalledTimes(1);
  });

  it("invokes the help handler for Shift+?", () => {
    const handler = vi.fn();

    renderHook(() =>
      useKeyboardShortcuts({
        "shift+?": { handler, description: "Help" },
      }),
    );

    fireEvent.keyDown(window, { key: "?", shiftKey: true });

    expect(handler).toHaveBeenCalledTimes(1);
  });

  it("invokes the help handler for F1 outside editable fields", () => {
    const handler = vi.fn();

    renderHook(() =>
      useKeyboardShortcuts({
        f1: { handler, description: "Help" },
      }),
    );

    fireEvent.keyDown(window, { key: "F1" });

    expect(handler).toHaveBeenCalledTimes(1);
  });

  it("does not invoke F1 help when focus is in an input", () => {
    const handler = vi.fn();

    renderHook(() =>
      useKeyboardShortcuts({
        f1: { handler, description: "Help" },
      }),
    );

    const input = document.createElement("input");
    document.body.appendChild(input);
    input.focus();
    fireEvent.keyDown(input, { key: "F1", bubbles: true });

    expect(handler).not.toHaveBeenCalled();
  });

  it("removes the listener on unmount so handlers no longer run", () => {
    const handler = vi.fn();

    const { unmount } = renderHook(() =>
      useKeyboardShortcuts({
        "alt+n": { handler, description: "New request" },
      }),
    );

    unmount();

    fireEvent.keyDown(window, { key: "n", altKey: true });

    expect(handler).not.toHaveBeenCalled();
  });
});
