import { describe, expect, it } from "vitest";

import { parseAuditTrailRunIdFromSearch } from "@/lib/governance/audit-trail-run-id-url";

describe("audit-trail-run-id-url", () => {
  it("strips invisible format characters from pasted run id filters", () => {
    const zwj = "\u200D";
    expect(parseAuditTrailRunIdFromSearch(`${zwj}run-a${zwj}`)).toBe("run-a");
  });
});