import { fireEvent, render, screen } from "@testing-library/react";
import { useRef, useState } from "react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import { useFocusTrap } from "./useFocusTrap";

function TrapHarness({ startOpen = true, lastDisabled = false }: { startOpen?: boolean; lastDisabled?: boolean }) {
  const [open, setOpen] = useState(startOpen);
  const rootRef = useRef<HTMLDivElement>(null);
  useFocusTrap(rootRef, open);

  return (
    <>
      <button type="button" onClick={() => setOpen(true)}>Open trap</button>
      {open ? (
        <div ref={rootRef} role="dialog" aria-label="First dialog">
          <button type="button" tabIndex={0} disabled>Disabled edge</button>
          <button type="button" tabIndex={-2}>Programmatic only</button>
          <div aria-hidden="true"><button type="button">Hidden edge</button></div>
          <div inert><button type="button">Inert edge</button></div>
          <button type="button" onClick={() => setOpen(false)}>First</button>
          <button type="button" disabled={lastDisabled}>Last</button>
        </div>
      ) : null}
      <div role="alertdialog" aria-label="Other dialog">
        <button type="button">Other dialog action</button>
      </div>
    </>
  );
}

describe("useFocusTrap", () => {
  beforeEach(() => {
    const rect = new DOMRect(0, 0, 100, 24);
    vi.spyOn(HTMLElement.prototype, "getClientRects").mockReturnValue(
      Object.assign([rect], { item: (index: number) => index === 0 ? rect : null }),
    );
  });

  afterEach(() => vi.restoreAllMocks());

  it("wraps only between available controls and restores focus to the trigger", () => {
    render(<TrapHarness startOpen={false} />);
    const trigger = screen.getByRole("button", { name: "Open trap" });
    trigger.focus();
    fireEvent.click(trigger);

    const first = screen.getByRole("button", { name: "First" });
    const last = screen.getByRole("button", { name: "Last" });
    expect(first).toHaveFocus();

    expect(fireEvent.keyDown(first, { key: "Tab", shiftKey: true })).toBe(false);
    expect(last).toHaveFocus();
    expect(fireEvent.keyDown(last, { key: "Tab" })).toBe(false);
    expect(first).toHaveFocus();

    fireEvent.click(first);
    expect(trigger).toHaveFocus();
  });

  it("leaves Tab in a different dialog to that dialog", () => {
    render(<TrapHarness />);
    const action = screen.getByRole("button", { name: "Other dialog action" });
    action.focus();

    expect(fireEvent.keyDown(action, { key: "Tab", shiftKey: true })).toBe(true);
    expect(action).toHaveFocus();
  });

  it("does not run after a control handles Tab or when Tab belongs to the browser", () => {
    render(<TrapHarness />);
    const last = screen.getByRole("button", { name: "Last" });
    last.focus();

    const owned = new KeyboardEvent("keydown", { key: "Tab", bubbles: true, cancelable: true });
    owned.preventDefault();
    fireEvent(last, owned);
    expect(last).toHaveFocus();

    expect(fireEvent.keyDown(last, { key: "Tab", ctrlKey: true })).toBe(true);
    expect(last).toHaveFocus();
  });

  it("includes a control that becomes tabbable while the dialog is open", () => {
    const { rerender } = render(<TrapHarness lastDisabled />);
    const first = screen.getByRole("button", { name: "First" });
    const last = screen.getByRole("button", { name: "Last" });
    expect(first).toHaveFocus();
    expect(last).toBeDisabled();
    expect(fireEvent.keyDown(first, { key: "Tab", shiftKey: true })).toBe(false);
    expect(first).toHaveFocus();

    rerender(<TrapHarness lastDisabled={false} />);
    expect(last).toBeEnabled();
    expect(fireEvent.keyDown(first, { key: "Tab", shiftKey: true })).toBe(false);
    expect(last).toHaveFocus();
  });
});
