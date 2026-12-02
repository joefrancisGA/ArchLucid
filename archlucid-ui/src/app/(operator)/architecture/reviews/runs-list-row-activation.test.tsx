import { fireEvent, render, screen } from "@testing-library/react";
import { expect, it, vi } from "vitest";

import { shouldIgnoreRunsListRowActivation } from "./runs-list-row-activation";

it("does not open the review row when a nested action icon is clicked", () => {
  const openRow = vi.fn();
  const openAction = vi.fn();
  render(
    <div data-testid="row" onClick={(event) => {
      if (!shouldIgnoreRunsListRowActivation(event.target)) openRow();
    }}>
      <button type="button" onClick={openAction}>
        <svg viewBox="0 0 10 10"><path data-testid="action-icon" d="M1 1L9 9" /></svg>
        Compare
      </button>
    </div>,
  );

  fireEvent.click(screen.getByTestId("action-icon"));
  expect(openAction).toHaveBeenCalledOnce();
  expect(openRow).not.toHaveBeenCalled();

  fireEvent.click(screen.getByTestId("row"));
  expect(openRow).toHaveBeenCalledOnce();
});
