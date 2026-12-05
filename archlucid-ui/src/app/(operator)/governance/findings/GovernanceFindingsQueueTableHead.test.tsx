import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { governanceFindingsActionsHeaderHelper, governanceFindingsDispositionHeaderHelper } from "@/app/(operator)/governance/findings/GovernanceFindingsQueueTableHead";

import { GovernanceFindingsQueueSortHeaderCell } from "./GovernanceFindingsQueueSortHeaderCell";

describe("GovernanceFindingsQueueTableHead helpers", () => {
  it("keeps decision rows out of finding disposition semantics", () => {
    expect(governanceFindingsDispositionHeaderHelper("assigned-to-me")).toContain("N/A");
    expect(governanceFindingsActionsHeaderHelper("tenant")).toContain("stored run");
  });

  it("announces sort direction on only the active findings column header", () => {
    const onSort = vi.fn();
    const table = (sortAsc: boolean) => (
      <table><thead><tr>
        <GovernanceFindingsQueueSortHeaderCell
          label="Finding" sortKey="title" activeSortKey="severity" sortAsc={sortAsc} onSort={onSort}
        />
        <GovernanceFindingsQueueSortHeaderCell
          label="Severity" sortKey="severity" activeSortKey="severity" sortAsc={sortAsc} onSort={onSort}
        />
      </tr></thead></table>
    );
    const { rerender } = render(table(false));
    expect(screen.getByRole("columnheader", { name: /Severity/ })).toHaveAttribute("aria-sort", "descending");
    expect(screen.getByRole("columnheader", { name: /Finding/ })).not.toHaveAttribute("aria-sort");

    rerender(table(true));
    expect(screen.getByRole("columnheader", { name: /Severity/ })).toHaveAttribute("aria-sort", "ascending");
    fireEvent.click(screen.getByRole("button", { name: "Sort by Finding" }));
    expect(onSort).toHaveBeenCalledWith("title");
  });
});
