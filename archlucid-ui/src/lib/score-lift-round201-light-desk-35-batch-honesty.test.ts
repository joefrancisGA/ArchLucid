import { describe, expect, it } from "vitest";

import { SECURENOW_AZURE_COMPATIBILITY_DAY2_CHECKLIST_INTRO } from "@/lib/product-line/securenow-azure-compatibility-day2-checklist-copy";
import { BUYER_TRAIL_RELATIONSHIP_NOT_STORED_LABEL } from "@/lib/graph-buyer-trail-relationship-copy";

describe("score lift round201 light desk 35 batch honesty", () => {
  it("names day-2 Azure compatibility vs reader-scoped capture", () => {
    expect(SECURENOW_AZURE_COMPATIBILITY_DAY2_CHECKLIST_INTRO).toContain("reader-scoped");
    expect(SECURENOW_AZURE_COMPATIBILITY_DAY2_CHECKLIST_INTRO).toContain("Day-2");
  });

  it("keeps buyer-trail relationship omission line canonical", () => {
    expect(BUYER_TRAIL_RELATIONSHIP_NOT_STORED_LABEL).toContain("Relationship was not stored");
  });
});