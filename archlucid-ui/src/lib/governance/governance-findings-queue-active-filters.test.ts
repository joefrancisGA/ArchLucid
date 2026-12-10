import { describe, expect, it } from "vitest";

import { EMPTY_FINDINGS_NATURAL_LANGUAGE_FACETS } from "@/lib/findings/findings-natural-language-filter";

import {
  governanceFindingsQueueActiveFilterChips,
  governanceFindingsQueueActiveFiltersSummary,
} from "./governance-findings-queue-active-filters";

describe("governanceFindingsQueueActiveFilterChips", () => {
  it("includes text search in active filter chips", () => {
    const chips = governanceFindingsQueueActiveFilterChips({
      registerFilter: "all",
      jobView: "all",
      nlFacets: EMPTY_FINDINGS_NATURAL_LANGUAGE_FACETS,
      jobViewFilterActive: false,
      searchQuery: "payments",
    });

    expect(chips).toEqual([{ id: "search-query", label: 'Search "payments"' }]);
  });

  it("includes register filters and omits whitespace-only search", () => {
    const chips = governanceFindingsQueueActiveFilterChips({
      registerFilter: "open",
      jobView: "all",
      nlFacets: EMPTY_FINDINGS_NATURAL_LANGUAGE_FACETS,
      jobViewFilterActive: false,
      searchQuery: "   ",
    });

    expect(chips).toEqual([{ id: "register-open", label: "Open" }]);
    expect(governanceFindingsQueueActiveFiltersSummary(chips)).toBe("Open");
    expect(governanceFindingsQueueActiveFiltersSummary([])).toBeNull();
  });
});
