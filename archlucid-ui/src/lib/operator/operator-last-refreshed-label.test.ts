import { describe, expect, it } from "vitest";

import {
  OPERATOR_NOT_REFRESHED_LABEL,
  operatorFreshnessMetadataClockValue,
  operatorFreshnessMetadataLabel,
  operatorFreshnessMetadataWithClockLabel,
  operatorHomeDataCurrencyStaleCue,
  operatorHomeDataCurrencyValue,
  OPERATOR_HOME_DATA_STALE_THRESHOLD_MS,
  operatorLastRefreshedClockLabel,
  operatorLastRefreshedExactLabel,
  operatorLastRefreshedLabel,
} from "@/lib/operator/operator-last-refreshed-label";

describe("operatorLastRefreshedClockLabel", () => {
  it("formats single-digit hours without a leading zero and omits seconds", () => {
    const refreshedAt = new Date("2026-01-15T18:07:26.000Z");
    const label = operatorLastRefreshedClockLabel(refreshedAt);

    expect(label).not.toBeNull();
    expect(label).toMatch(/1:07/);
    expect(label).toMatch(/EST/);
    expect(label).not.toMatch(/1:07:26/);
    expect(label).not.toMatch(/01:07/);
  });

  it("uses Eastern daylight time in summer", () => {
    const refreshedAt = new Date("2026-08-15T18:07:26.000Z");
    const label = operatorLastRefreshedClockLabel(refreshedAt);

    expect(label).toMatch(/2:07/);
    expect(label).toMatch(/EDT/);
  });
});

describe("operatorFreshnessMetadataClockValue", () => {
  it("keeps single-digit hours without a leading zero in the visible clock", () => {
    const refreshedAt = new Date("2026-01-15T18:07:26.000Z");
    const label = operatorFreshnessMetadataClockValue(refreshedAt);

    expect(label).toMatch(/1:07/);
    expect(label).toMatch(/EST/);
    expect(label).not.toMatch(/1:07:26/);
    expect(label).not.toMatch(/01:07/);
  });
});

describe("operatorHomeDataCurrencyValue", () => {
  it("uses minute-precision clock when just refreshed", () => {
    const refreshedAt = new Date();
    const label = operatorHomeDataCurrencyValue(refreshedAt);

    expect(label).toMatch(/\d{1,2}:\d{2}/);
    expect(label).not.toMatch(/:\d{2}:\d{2}/);
    expect(label.toLowerCase()).not.toMatch(/\bnow\b/);
  });

  it("uses relative age with a visible clock parenthetical for older refreshes", () => {
    const refreshedAt = new Date(Date.now() - 2 * 60 * 60 * 1000);
    const label = operatorHomeDataCurrencyValue(refreshedAt);

    expect(label).toMatch(/hour/);
    expect(label).toMatch(/\(\d{1,2}:\d{2}/);
  });

  it("treats an invalid Date like a missing refresh instead of formatting garbage", () => {
    expect(operatorHomeDataCurrencyValue(new Date(Number.NaN))).toBe(OPERATOR_NOT_REFRESHED_LABEL);
  });
});

describe("operatorLastRefreshedLabel", () => {
  it("reports not-refreshed for null and undefined", () => {
    expect(operatorLastRefreshedLabel(null)).toBe(OPERATOR_NOT_REFRESHED_LABEL);
    expect(operatorLastRefreshedLabel(undefined)).toBe(OPERATOR_NOT_REFRESHED_LABEL);
  });

  it("formats a recent refresh as relative age instead of a locale timestamp", () => {
    const label = operatorLastRefreshedLabel(new Date(Date.now() - 5 * 60 * 1000));

    expect(label).toMatch(/minute/);
    expect(label).not.toMatch(/\d{1,2}:\d{2}:\d{2}/);
  });

  it("treats an invalid Date like a missing refresh instead of throwing", () => {
    expect(operatorLastRefreshedLabel(new Date(Number.NaN))).toBe(OPERATOR_NOT_REFRESHED_LABEL);
  });
});

describe("operatorFreshnessMetadataLabel", () => {
  it("omits the prefix before the first refresh so the line does not read as a broken timestamp", () => {
    const label = operatorFreshnessMetadataLabel({
      prefix: "Last refreshed",
      lastRefreshedAt: null,
      refreshingLabel: null,
    });

    expect(label).toBe(OPERATOR_NOT_REFRESHED_LABEL);
    expect(label).not.toMatch(/Last refreshed/);
  });

  it("qualifies a real timestamp with the prefix", () => {
    const label = operatorFreshnessMetadataLabel({
      prefix: "Last refreshed",
      lastRefreshedAt: new Date(Date.now() - 5 * 60 * 1000),
      refreshingLabel: null,
    });

    expect(label).toMatch(/^Last refreshed: /);
    expect(label).toMatch(/minute/);
  });

  it("prefers the in-flight label over both other states", () => {
    expect(
      operatorFreshnessMetadataLabel({
        prefix: "Last refreshed",
        lastRefreshedAt: new Date(),
        refreshingLabel: "Refreshing…",
      }),
    ).toBe("Refreshing…");

    expect(
      operatorFreshnessMetadataLabel({
        prefix: "Last refreshed",
        lastRefreshedAt: null,
        refreshingLabel: "Refreshing…",
      }),
    ).toBe("Refreshing…");
  });

  it("treats undefined like a missing timestamp", () => {
    expect(
      operatorFreshnessMetadataLabel({
        prefix: "Last refreshed",
        lastRefreshedAt: undefined,
        refreshingLabel: null,
      }),
    ).toBe(OPERATOR_NOT_REFRESHED_LABEL);
  });
});

describe("operatorFreshnessMetadataWithClockLabel", () => {
  it("appends a visible clock parenthetical when a timestamp exists", () => {
    const refreshedAt = new Date("2026-01-15T12:00:00.000Z");
    const label = operatorFreshnessMetadataWithClockLabel({
      prefix: "Last refreshed",
      lastRefreshedAt: refreshedAt,
      refreshingLabel: null,
    });

    expect(label).toMatch(/^Last refreshed: /);
    expect(label).toMatch(/\(\d{1,2}:\d{2}/);
    expect(label).not.toMatch(/\d{1,2}:\d{2}:\d{2}/);
    expect(label).not.toContain("title");
  });

  it("omits the locale now relative when a clock timestamp is visible", () => {
    const label = operatorFreshnessMetadataWithClockLabel({
      prefix: "Updated",
      lastRefreshedAt: new Date(),
      refreshingLabel: null,
    });

    expect(label.toLowerCase()).not.toMatch(/\bnow\b/);
    expect(label).toMatch(/^Updated: \d{1,2}:\d{2}/);
    expect(label).not.toMatch(/:\d{2}:\d{2}/);
  });

  it("prefers the in-flight label and omits the clock", () => {
    expect(
      operatorFreshnessMetadataWithClockLabel({
        prefix: "Last refreshed",
        lastRefreshedAt: new Date(),
        refreshingLabel: "Refreshing…",
      }),
    ).toBe("Refreshing…");
  });
});

describe("operatorLastRefreshedExactLabel", () => {
  it("omits the tooltip value when nothing has been refreshed", () => {
    expect(operatorLastRefreshedExactLabel(null)).toBeUndefined();
    expect(operatorLastRefreshedExactLabel(undefined)).toBeUndefined();
  });

  it("keeps the exact timestamp available for the tooltip in the product default zone", () => {
    const refreshedAt = new Date("2026-01-15T12:00:00.000Z");

    expect(operatorLastRefreshedExactLabel(refreshedAt)).toBe("1/15/2026, 7:00 AM EST");
  });
});

describe("operatorHomeDataCurrencyStaleCue", () => {
  it("marks a refresh stale only after the five-minute boundary", () => {
    const refreshedAt = new Date("2026-09-01T12:00:00.000Z");

    expect(operatorHomeDataCurrencyStaleCue(refreshedAt, Date.parse("2026-09-01T12:05:00.000Z"))).toBeNull();
    expect(operatorHomeDataCurrencyStaleCue(refreshedAt, Date.parse("2026-09-01T12:05:00.001Z"))).toBe(
      "Data may be stale — refresh to update counts.",
    );
  });

  it("does not report stale data when the refresh timestamp is invalid", () => {
    expect(operatorHomeDataCurrencyStaleCue(new Date(Number.NaN))).toBeNull();
  });

  it("reports stale data with a visible cue past the threshold", () => {
    const refreshedAt = new Date(Date.now() - OPERATOR_HOME_DATA_STALE_THRESHOLD_MS - 1_000);
    const cue = operatorHomeDataCurrencyStaleCue(refreshedAt);

    expect(cue).toMatch(/stale/i);
    expect(operatorHomeDataCurrencyStaleCue(new Date())).toBeNull();
  });
});
