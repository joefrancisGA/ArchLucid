import { describe, expect, it } from "vitest";

import { parseAlertsInboxSeverityFromSearch } from "@/lib/governance/alerts-inbox-severity-url";

describe("alerts-inbox-severity-url", () => {
  it("accepts lowercase severity deep links with canonical chip casing", () => {
    expect(parseAlertsInboxSeverityFromSearch("critical")).toBe("Critical");
    expect(parseAlertsInboxSeverityFromSearch("high")).toBe("High");
  });
});