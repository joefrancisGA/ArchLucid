import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { RunIdPickerDropdownList } from "./RunIdPickerDropdownList";

function renderPicker(displayName: string) {
  const onSelectRun = vi.fn();
  const row = {
    runId: "review-1",
    projectId: "project-1",
    createdUtc: "2026-01-01T00:00:00Z",
    displayName,
  };

  render(
    <RunIdPickerDropdownList
      controlId="review-picker"
      popupContainerClass=""
      popupUsesListbox
      loading={false}
      loadError={null}
      showNoMatches={false}
      filtered={[row]}
      hiddenMatchCount={0}
      activeIndex={0}
      value=""
      useBuyerFacingRunLabels={false}
      retrying={false}
      onRetry={() => undefined}
      onSelectRun={onSelectRun}
    />,
  );

  return { row, onSelectRun };
}

describe("RunIdPickerDropdownList", () => {
  it.each(["😀", "e\u0301", "👩‍💻"])("keeps the display cut outside %s", (character) => {
    const prefix = "x".repeat(50);
    const { row, onSelectRun } = renderPicker(prefix + character + " classification");

    expect(screen.getByText(prefix + "…")).toBeInTheDocument();
    fireEvent.click(screen.getByRole("option"));
    expect(onSelectRun).toHaveBeenCalledExactlyOnceWith(row);
  });

  it("does not shorten a label that fits", () => {
    renderPicker("Infrastructure 👩‍💻");
    expect(screen.getByText("Infrastructure 👩‍💻")).toBeInTheDocument();
  });
});
