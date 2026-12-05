import { describe, expect, it } from "vitest";

import { severityFromTrace, severitySortRank } from "./sponsor-finding-severity";

describe("severityFromTrace", () => {
  it("maps empty to not-stored copy", () => {
    expect(severityFromTrace("")).toBe("Severity was not stored.");
    expect(severityFromTrace(null)).toBe("Severity was not stored.");
  });

  it("keeps critical and severe distinct from high", () => {
    expect(severityFromTrace("Critical")).toBe("Critical");
    expect(severityFromTrace("severe")).toBe("Severe");
    expect(severityFromTrace("high")).toBe("High");
  });

  it("maps medium", () => {
    expect(severityFromTrace("Medium confidence")).toBe("Medium");
  });

  it("maps low", () => {
    expect(severityFromTrace("Low")).toBe("Low");
  });

  it("does not cut a stored custom label inside a joined emoji", () => {
    const prefix = "x".repeat(28);
    expect(severityFromTrace(prefix + "👩‍💻 custom")).toBe(prefix + "…");
  });

  it("does not treat unrelated substrings as severity buckets", () => {
    expect(severityFromTrace("Allowlist misconfiguration")).toBe("Allowlist misconfiguration");
    expect(severitySortRank("Allowlist misconfiguration")).toBe(50);
  });
});

describe("severitySortRank", () => {
  it("orders critical before high before medium", () => {
    expect(severitySortRank("Critical")).toBeLessThan(severitySortRank("High"));
    expect(severitySortRank("High")).toBeLessThan(severitySortRank("Medium"));
    expect(severitySortRank("Medium")).toBeLessThan(severitySortRank("Low"));
  });

  it("puts empty last", () => {
    expect(severitySortRank("High")).toBeLessThan(severitySortRank(""));
  });
});
