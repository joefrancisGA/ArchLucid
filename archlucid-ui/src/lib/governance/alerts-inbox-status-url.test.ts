import { describe, expect, it } from "vitest";

import { parseAlertsInboxStatusFromSearch } from "@/lib/governance/alerts-inbox-status-url";

describe("alerts-inbox-status-url", () => {
  it("accepts lowercase status deep links with canonical chip casing", () => {
    expect(parseAlertsInboxStatusFromSearch("resolved")).toBe("Resolved");
    expect(parseAlertsInboxStatusFromSearch("acknowledged")).toBe("Acknowledged");
  });

  it("maps lowercase all to the all-statuses chip value instead of defaulting to Open", () => {
    expect(parseAlertsInboxStatusFromSearch("all")).toBe("__all__");
  });
});