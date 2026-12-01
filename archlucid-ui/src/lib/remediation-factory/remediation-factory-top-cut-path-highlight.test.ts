import { describe, expect, it } from "vitest";

import {
  remediationFactoryTopCutAdditionalPathIds,
  remediationFactoryTopCutPathHighlightPressed,
  resolveRemediationFactoryTopCutHighlightPathId,
} from "@/lib/remediation-factory/remediation-factory-top-cut-path-highlight";

describe("remediation-factory-top-cut-path-highlight", () => {
  it("highlights the selected path when it is not the first collapsed id", () => {
    const collapsedPathIds = ["path-first", "path-selected"];

    expect(resolveRemediationFactoryTopCutHighlightPathId(collapsedPathIds, "path-selected")).toBe(
      "path-selected",
    );
    expect(remediationFactoryTopCutAdditionalPathIds(collapsedPathIds, "path-selected")).toEqual([
      "path-first",
    ]);
  });

  it("uses the first non-empty collapsed path when leading ids are blank", () => {
    expect(resolveRemediationFactoryTopCutHighlightPathId(["", "  path-a  "], null)).toBe("path-a");
  });

  it("omits blank collapsed path ids from additional chips", () => {
    expect(
      remediationFactoryTopCutAdditionalPathIds(["", "  path-a  ", "path-b"], "path-a"),
    ).toEqual(["path-b"]);
    expect(remediationFactoryTopCutAdditionalPathIds(["", "path-b", "  path-a  "], null)).toEqual([
      "path-b",
      "path-a",
    ]);
  });

  it("matches a selected path id when the stored selection includes padding", () => {
    const collapsedPathIds = ["path-first", "path-selected"];

    expect(
      resolveRemediationFactoryTopCutHighlightPathId(collapsedPathIds, "  path-selected  "),
    ).toBe("path-selected");
  });

  it("treats a padded highlight path id as pressed for the trimmed selection", () => {
    expect(remediationFactoryTopCutPathHighlightPressed("  path-selected  ", "path-selected")).toBe(true);
    expect(remediationFactoryTopCutPathHighlightPressed("path-selected", "  path-selected  ")).toBe(true);
    expect(remediationFactoryTopCutPathHighlightPressed("path-other", "path-selected")).toBe(false);
  });
});
