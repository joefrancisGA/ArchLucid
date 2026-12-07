import { describe, expect, it } from "vitest";

import {
  parseAuditTrailActionFromSearch,
  parseAuditTrailActorFromSearch,
  parseAuditTrailSearchQueryFromSearch,
} from "@/lib/governance/audit-trail-filters-url";

describe("audit-trail-filters-url parsers", () => {
  it("trims padded audit action tokens from bookmarked URLs", () => {
    expect(parseAuditTrailActionFromSearch(" ReviewCompleted")).toBe("ReviewCompleted");
  });

  it("trims padded actor and search query tokens", () => {
    expect(parseAuditTrailActorFromSearch(" architect@contoso.com ")).toBe("architect@contoso.com");
    expect(parseAuditTrailSearchQueryFromSearch(" correlation-1 ")).toBe("correlation-1");
  });
});