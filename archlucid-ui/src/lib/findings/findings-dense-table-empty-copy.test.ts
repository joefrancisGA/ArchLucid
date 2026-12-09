import { describe, expect, it } from "vitest";

import {
  FINDINGS_DENSE_TABLE_EMPTY_NOT_STORED_COPY,
  formatFindingsDenseTableEmptyCopy,
} from "./findings-dense-table-empty-copy";

describe("findings-dense-table-empty-copy", () => {
  it("keeps not-stored copy when the review truly has zero findings", () => {
    expect(
      formatFindingsDenseTableEmptyCopy({ visibleCount: 0, storedFindingsCount: 0 }),
    ).toBe(FINDINGS_DENSE_TABLE_EMPTY_NOT_STORED_COPY);
  });

  it("explains filter-empty when stored rows exist but none are visible", () => {
    expect(
      formatFindingsDenseTableEmptyCopy({ visibleCount: 0, storedFindingsCount: 9 }),
    ).toContain("No findings match the current filters");
    expect(
      formatFindingsDenseTableEmptyCopy({ visibleCount: 0, storedFindingsCount: 9 }),
    ).toContain("9 stored findings are hidden");
  });
});