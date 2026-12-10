import { describe, expect, it } from "vitest";

import { engagementScoreSeverityKind } from "@/lib/tenant-health-engagement-severity";

describe("engagementScoreSeverityKind", () => {
  it("maps low engagement to Critical", () => {
    expect(engagementScoreSeverityKind(10)).toBe("critical");
  });

  it("maps mid engagement to Medium", () => {
    expect(engagementScoreSeverityKind(45)).toBe("medium");
  });

  it("maps high engagement to Low", () => {
    expect(engagementScoreSeverityKind(80)).toBe("low");
  });

  it("uses medium severity at the critical boundary", () => {
    expect(engagementScoreSeverityKind(30)).toBe("medium");
    expect(engagementScoreSeverityKind(59)).toBe("medium");
    expect(engagementScoreSeverityKind(60)).toBe("low");
  });
});
