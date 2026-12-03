import { describe, expect, it } from "vitest";

import { governanceFindingsActionsHeaderHelper, governanceFindingsDispositionHeaderHelper } from "@/app/(operator)/governance/findings/GovernanceFindingsQueueTableHead";

describe("GovernanceFindingsQueueTableHead helpers", () => {
  it("keeps decision rows out of finding disposition semantics", () => {
    expect(governanceFindingsDispositionHeaderHelper("assigned-to-me")).toContain("N/A");
    expect(governanceFindingsActionsHeaderHelper("tenant")).toContain("stored run");
  });
});