import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { ArchitectureDraftStructuredBriefConfirmableChipList } from "./ArchitectureDraftStructuredBriefConfirmableChipList";

describe("ArchitectureDraftStructuredBriefConfirmableChipList", () => {
  it("keeps composing Enter for candidate selection until ordinary Enter adds the chip", () => {
    const onAdd = vi.fn();
    render(
      <ArchitectureDraftStructuredBriefConfirmableChipList
        label="Constraints"
        hint=""
        inputId="constraints"
        items={[]}
        suggestedItems={[]}
        invalid={false}
        disabled={false}
        onAdd={onAdd}
        onRemove={vi.fn()}
        onConfirmSuggested={vi.fn()}
        onDenySuggested={vi.fn()}
      />,
    );
    const input = screen.getByRole("textbox", { name: "Constraints" });
    fireEvent.change(input, { target: { value: "確認" } });

    expect(fireEvent.keyDown(input, { key: "Enter", isComposing: true })).toBe(true);
    expect(onAdd).not.toHaveBeenCalled();
    expect(input).toHaveValue("確認");

    fireEvent.keyDown(input, { key: "Enter" });
    expect(onAdd).toHaveBeenCalledExactlyOnceWith("確認");
    expect(input).toHaveValue("");
  });
});
