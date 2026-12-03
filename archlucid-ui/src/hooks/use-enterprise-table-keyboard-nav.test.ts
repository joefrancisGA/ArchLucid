import { createElement } from "react";
import { fireEvent, render } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { useEnterpriseTableKeyboardNav } from "./use-enterprise-table-keyboard-nav";

function KeyboardNavHarness(props: { rowCount: number; onActivateRow: (index: number) => void }) {
  const nav = useEnterpriseTableKeyboardNav({
    rowCount: props.rowCount,
    onActivateRow: props.onActivateRow,
  });

  return createElement(
    "div",
    {
      tabIndex: 0,
      onKeyDown: nav.onTableKeyDown,
      "data-focused": nav.focusedRowIndex,
    },
    "table",
    createElement("input", { type: "checkbox", "aria-label": "Select finding" }),
    createElement("a", { href: "/evidence" }, createElement("span", null, "Open evidence")),
    createElement("input", { "aria-label": "Filter findings" }),
    createElement("div", {
      onKeyDown: (event: { key: string; preventDefault: () => void }) => {
        if (event.key === "Enter") event.preventDefault();
      },
    }, "Handled row"),
  );
}

describe("useEnterpriseTableKeyboardNav", () => {
  it("leaves keyboard activation to nested checkboxes and links", () => {
    const onActivateRow = vi.fn();
    const { getByRole, getByText } = render(
      createElement(KeyboardNavHarness, { rowCount: 3, onActivateRow }),
    );

    expect(fireEvent.keyDown(getByRole("checkbox", { name: "Select finding" }), { key: " " })).toBe(true);
    expect(fireEvent.keyDown(getByText("Open evidence"), { key: "Enter" })).toBe(true);
    expect(onActivateRow).not.toHaveBeenCalled();
  });

  it("does not treat typed letters or modified key combinations as row movement", () => {
    const { getByText, getByRole } = render(
      createElement(KeyboardNavHarness, { rowCount: 3, onActivateRow: vi.fn() }),
    );
    const region = getByText("table");

    expect(fireEvent.keyDown(getByRole("textbox", { name: "Filter findings" }), { key: "j" })).toBe(true);
    expect(fireEvent.keyDown(region, { key: "j", ctrlKey: true })).toBe(true);
    expect(region).toHaveAttribute("data-focused", "0");
  });

  it("does not repeat an activation already handled by a descendant", () => {
    const onActivateRow = vi.fn();
    const { getByText } = render(
      createElement(KeyboardNavHarness, { rowCount: 3, onActivateRow }),
    );

    fireEvent.keyDown(getByText("Handled row"), { key: "Enter" });
    expect(onActivateRow).not.toHaveBeenCalled();
  });

  it("moves focus with j/k and activates on Enter", () => {
    const onActivateRow = vi.fn();
    const { getByText } = render(
      createElement(KeyboardNavHarness, { rowCount: 3, onActivateRow }),
    );
    const region = getByText("table");

    fireEvent.keyDown(region, { key: "j" });
    expect(region.getAttribute("data-focused")).toBe("1");

    fireEvent.keyDown(region, { key: "k" });
    expect(region.getAttribute("data-focused")).toBe("0");

    fireEvent.keyDown(region, { key: "Enter" });
    expect(onActivateRow).toHaveBeenCalledWith(0);
  });

  it("keeps keyboard activation on visible rows when filtering shrinks the table", () => {
    const onActivateRow = vi.fn();
    const { getByText, rerender } = render(
      createElement(KeyboardNavHarness, { rowCount: 4, onActivateRow }),
    );
    const region = getByText("table");

    for (let index = 0; index < 3; index++) {
      fireEvent.keyDown(region, { key: "ArrowDown" });
    }
    fireEvent.keyDown(region, { key: "Enter" });
    expect(onActivateRow).toHaveBeenLastCalledWith(3);
    onActivateRow.mockClear();

    rerender(createElement(KeyboardNavHarness, { rowCount: 2, onActivateRow }));
    fireEvent.keyDown(region, { key: "Enter" });
    expect(onActivateRow).toHaveBeenLastCalledWith(1);
    expect(region).toHaveAttribute("data-focused", "1");
    fireEvent.keyDown(region, { key: "ArrowUp" });
    fireEvent.keyDown(region, { key: " " });
    expect(onActivateRow).toHaveBeenLastCalledWith(0);

    rerender(createElement(KeyboardNavHarness, { rowCount: 0, onActivateRow }));
    onActivateRow.mockClear();
    fireEvent.keyDown(region, { key: "Enter" });
    expect(onActivateRow).not.toHaveBeenCalled();
  });
});
