import { describe, expect, it } from "vitest";

import { resolveProductLineRouteBlockedTimeToValueLine } from "./product-line-route-blocked-time-to-value-copy";

describe("product-line-route-blocked-time-to-value-copy", () => {
  it("names SecureNow Reader capture and ArchLucid finalize paths", () => {
    expect(resolveProductLineRouteBlockedTimeToValueLine({ activeProductLine: "security" })).toMatch(/Reader capture/i);
    expect(resolveProductLineRouteBlockedTimeToValueLine({ activeProductLine: "architecture" })).toMatch(/finalize/i);
  });
});
