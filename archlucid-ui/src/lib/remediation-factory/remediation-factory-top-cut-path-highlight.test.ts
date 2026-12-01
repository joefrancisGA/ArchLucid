import { describe, expect, it } from "vitest";

import {
  remediationFactoryTopCutAdditionalPathIds,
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

  it("matches a selected path id when the stored selection includes padding", () => {
    const collapsedPathIds = ["path-first", "path-selected"];

    expect(
      resolveRemediationFactoryTopCutHighlightPathId(collapsedPathIds, "  path-selected  "),
    ).toBe("path-selected");
  });
});
