import { describe, expect, it } from "vitest";

import {
  architectureDiagramSelectionHrefFromSearch,
  architectureDiagramSelectionUrlNeedsCleanup,
  parseArchitectureDiagramSelectionFromSearch,
  resolveArchitectureDiagramCommittedSearch,
} from "@/lib/architecture/architecture-diagram-selection-url";

describe("architectureDiagramSelectionUrlNeedsCleanup", () => {
  it("flags diagId without diagKind", () => {
    const parsed = parseArchitectureDiagramSelectionFromSearch("?diagId=api");

    expect(architectureDiagramSelectionUrlNeedsCleanup(parsed)).toBe(true);
  });

  it("strips orphan diagId when syncing a cleared selection", () => {
    const href = architectureDiagramSelectionHrefFromSearch(
      "?tab=architecture&diagId=api",
      { elementKind: null, elementId: null, editorOpen: false },
      "/architecture/reviews/run-1",
    );

    expect(href).not.toContain("diagId=");
    expect(href).toContain("tab=architecture");
  });
});
describe("resolveArchitectureDiagramCommittedSearch", () => {
  it("keeps a committed editor toggle when the selected node has not changed", () => {
    const open = "tab=architecture&diagKind=node&diagId=api&diagEdit=1";
    const closed = "tab=architecture&diagKind=node&diagId=api";

    expect(parseArchitectureDiagramSelectionFromSearch(
      resolveArchitectureDiagramCommittedSearch(closed, open),
    ).editorOpen).toBe(true);
    expect(parseArchitectureDiagramSelectionFromSearch(
      resolveArchitectureDiagramCommittedSearch(open, closed),
    ).editorOpen).toBe(false);
  });

  it("prefers committed window diagram params when the router search is stale", () => {
    expect(
      resolveArchitectureDiagramCommittedSearch(
        "diagKind=node&diagId=api",
        "diagKind=node&diagId=gateway",
      ),
    ).toBe("diagKind=node&diagId=gateway");
  });

  it("keeps the router key when diagram params already match", () => {
    expect(
      resolveArchitectureDiagramCommittedSearch(
        "tab=architecture&diagKind=node&diagId=api",
        "diagKind=node&diagId=api",
      ),
    ).toBe("tab=architecture&diagKind=node&diagId=api");
  });

  it("falls back to the committed search when the router key is still empty", () => {
    expect(
      resolveArchitectureDiagramCommittedSearch("", "diagKind=node&diagId=api"),
    ).toBe("diagKind=node&diagId=api");
  });
});
