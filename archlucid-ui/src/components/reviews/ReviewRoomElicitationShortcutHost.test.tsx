import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import { ReviewRoomElicitationShortcutHost } from "./ReviewRoomElicitationShortcutHost";

const mocks = vi.hoisted(() => ({ findRoom: vi.fn(), isWorkingMode: true }));
vi.mock("@/components/WorkspaceModeProvider", () => ({
  useWorkspaceMode: () => ({ isWorkingMode: mocks.isWorkingMode }),
}));
vi.mock("@/lib/command-palette-work-action-dom", () => ({
  queryVisibleReviewRoomEnterControl: mocks.findRoom,
}));

describe("ReviewRoomElicitationShortcutHost", () => {
  it("activates the Room control for an ordinary Alt+M and ignores a held key", () => {
    const clickRoom = vi.fn();
    render(<><ReviewRoomElicitationShortcutHost /><button onClick={clickRoom}>Room</button></>);
    mocks.findRoom.mockReturnValue(screen.getByRole("button", { name: "Room" }));

    fireEvent.keyDown(document.body, { altKey: true, key: "m" });
    fireEvent.keyDown(document.body, { altKey: true, key: "m", repeat: true });
    expect(clickRoom).toHaveBeenCalledTimes(1);
  });

  it("does not run on reader desks or from editable controls", () => {
    const clickRoom = vi.fn();
    const ui = <><ReviewRoomElicitationShortcutHost /><button onClick={clickRoom}>Room</button><input aria-label="Answer" /></>;
    const { rerender } = render(ui);
    mocks.findRoom.mockReturnValue(screen.getByRole("button", { name: "Room" }));

    fireEvent.keyDown(screen.getByRole("textbox", { name: "Answer" }), { altKey: true, key: "m" });
    mocks.isWorkingMode = false;
    try {
      rerender(<><ReviewRoomElicitationShortcutHost /><button onClick={clickRoom}>Room</button></>);
      fireEvent.keyDown(document.body, { altKey: true, key: "m" });
      expect(clickRoom).not.toHaveBeenCalled();
    } finally {
      mocks.isWorkingMode = true;
    }
  });

  it("respects consumed, composition, and dialog-local key events", () => {
    const clickRoom = vi.fn();
    render(
      <>
        <ReviewRoomElicitationShortcutHost />
        <button onClick={clickRoom}>Room</button>
        <button onKeyDown={(event) => event.preventDefault()}>Local shortcut</button>
        <div role="dialog" aria-label="Open dialog"><button>Dialog action</button></div>
      </>,
    );
    mocks.findRoom.mockReturnValue(screen.getByRole("button", { name: "Room" }));

    fireEvent.keyDown(screen.getByRole("button", { name: "Local shortcut" }), { altKey: true, key: "m" });
    fireEvent.keyDown(document.body, { altKey: true, key: "m", isComposing: true });
    fireEvent.keyDown(screen.getByRole("button", { name: "Dialog action" }), { altKey: true, key: "m" });
    expect(clickRoom).not.toHaveBeenCalled();
  });
});
