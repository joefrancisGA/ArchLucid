import { describe, expect, it } from "vitest";

import {
  architectureDiagramSelectionHrefFromSearch,
  architectureDiagramSelectionUrlNeedsCleanup,
  parseArchitectureDiagramSelectionFromSearch,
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
