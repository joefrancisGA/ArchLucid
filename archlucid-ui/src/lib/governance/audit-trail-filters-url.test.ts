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

  it("strips zero-width format characters from pasted audit filter tokens", () => {
    const zwj = "\u200D";
    expect(parseAuditTrailActorFromSearch(`${zwj}architect@contoso.com${zwj}`)).toBe("architect@contoso.com");
    expect(parseAuditTrailActionFromSearch(`ReviewCompleted${zwj}`)).toBe("ReviewCompleted");
    expect(parseAuditTrailSearchQueryFromSearch(`correlation-1${zwj}`)).toBe("correlation-1");
  });
});