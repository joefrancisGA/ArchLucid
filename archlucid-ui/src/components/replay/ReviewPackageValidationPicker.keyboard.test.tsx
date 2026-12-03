import { act, fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { ReviewPackageValidationPicker } from "./ReviewPackageValidationPicker";

const { query } = vi.hoisted(() => ({ query: vi.fn() }));
const runs = [
  { runId: "first-review", projectId: "default", displayName: "Alpha review", createdUtc: "2026-10-01T12:00:00Z" },
  { runId: "second-review", projectId: "default", displayName: "Beta review", createdUtc: "2026-10-02T12:00:00Z" },
];

vi.mock("next/navigation", () => ({
  usePathname: () => "/internal/validate-route",
  useSearchParams: () => new URLSearchParams(),
  useRouter: () => ({ replace: vi.fn() }),
}));

vi.mock("@/hooks/use-ask-project-runs-query", () => ({
  useAskProjectRunsQuery: query,
}));

function renderPicker(loading = false) {
  query.mockReturnValue({
    data: { items: runs },
    isPending: loading,
    isFetching: false,
    isError: false,
    refetch: vi.fn(),
  });
  const onChange = vi.fn();
  const onRunPicked = vi.fn();
  render(<ReviewPackageValidationPicker value="" onChange={onChange} onRunPicked={onRunPicked} inputId="review" />);
  const input = screen.getByRole("combobox", { name: "Review" });
  act(() => input.focus());
  return { input, onChange, onRunPicked };
}

describe("replay review picker keyboard operation", () => {
  it("moves active descendant and selects the exact active review without moving DOM focus", () => {
    const { input, onChange, onRunPicked } = renderPicker();
    const [first, second] = screen.getAllByRole("option");

    expect(first.tabIndex).toBe(-1);
    fireEvent.keyDown(input, { key: "ArrowDown" });
    expect(input.getAttribute("aria-activedescendant")).toBe(first.id);
    expect(first.id).not.toBe("");
    expect(input).toHaveFocus();
    fireEvent.keyDown(input, { key: "ArrowDown" });
    expect(input).toHaveAttribute("aria-activedescendant", second.id);
    fireEvent.keyDown(input, { key: "Enter" });
    expect(onChange).toHaveBeenCalledExactlyOnceWith("second-review");
    expect(onRunPicked).toHaveBeenCalledExactlyOnceWith(runs[1]);
    expect(screen.queryByRole("listbox")).not.toBeInTheDocument();
    expect(input).toHaveFocus();
  });

  it("supports ArrowUp opening at the last option and Escape without selecting anything", () => {
    const { input, onChange } = renderPicker();
    const [, second] = screen.getAllByRole("option");
    fireEvent.keyDown(input, { key: "ArrowUp" });
    expect(input).toHaveAttribute("aria-activedescendant", second.id);
    fireEvent.keyDown(input, { key: "Escape" });
    expect(screen.queryByRole("listbox")).not.toBeInTheDocument();
    expect(input).not.toHaveAttribute("aria-activedescendant");
    expect(input).toHaveFocus();
    expect(onChange).not.toHaveBeenCalled();
  });

  it("does not advertise a listbox or activate a suggestion before options are loaded", () => {
    const { input, onChange } = renderPicker(true);
    expect(screen.queryByRole("listbox")).not.toBeInTheDocument();
    expect(input).not.toHaveAttribute("aria-controls");
    fireEvent.keyDown(input, { key: "ArrowDown" });
    fireEvent.keyDown(input, { key: "Enter" });
    expect(input).not.toHaveAttribute("aria-activedescendant");
    expect(onChange).not.toHaveBeenCalled();
  });

  it("still selects a clicked review", () => {
    const { onChange } = renderPicker();
    fireEvent.click(screen.getAllByRole("option")[0]);
    expect(onChange).toHaveBeenCalledExactlyOnceWith("first-review");
  });
});
