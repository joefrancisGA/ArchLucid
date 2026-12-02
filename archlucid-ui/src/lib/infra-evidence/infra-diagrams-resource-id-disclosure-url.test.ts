import { describe, expect, it } from "vitest";

import {
  infraDiagramsResourceIdDisclosureHrefFromSearch,
  parseInfraDiagramsResourceIdDisclosureOpenFromSearch,
} from "@/lib/infra-evidence/infra-diagrams-resource-id-disclosure-url";

describe("infra-diagrams-resource-id-disclosure-url", () => {
  it("treats on as open for resource id disclosure deep links", () => {
    expect(parseInfraDiagramsResourceIdDisclosureOpenFromSearch("on")).toBe(true);
    expect(parseInfraDiagramsResourceIdDisclosureOpenFromSearch("  ON  ")).toBe(true);
  });

  it("treats yes as open for resource id disclosure deep links", () => {
    expect(parseInfraDiagramsResourceIdDisclosureOpenFromSearch("yes")).toBe(true);
    expect(parseInfraDiagramsResourceIdDisclosureOpenFromSearch("  YES  ")).toBe(true);

    expect(
      infraDiagramsResourceIdDisclosureHrefFromSearch(
        "snapshotId=snap-1",
        true,
        "/governance/infrastructure/diagrams",
      ),
    ).toBe(
      "/governance/infrastructure/diagrams?snapshotId=snap-1&infraDiagramsResourceIdDisclosureOpen=1",
    );
  });
});
