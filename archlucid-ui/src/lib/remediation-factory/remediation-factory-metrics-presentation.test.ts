import { describe, expect, it } from "vitest";

import { formatRemediationFactoryFixedDecimal } from "@/lib/remediation-factory/remediation-factory-fixed-decimal";
import { buildRemediationFactoryExecutiveMetricTiles } from "@/lib/remediation-factory/remediation-factory-metrics-presentation";
import type { RemediationFactoryMetrics } from "@/lib/remediation-factory-types";

describe("remediation-factory-metrics-presentation", () => {
  it("carries through trailing nines without dropping fixed places", () => {
    expect(formatRemediationFactoryFixedDecimal(99.995, 2)).toBe("100.00");
    expect(formatRemediationFactoryFixedDecimal(19.995, 2)).toBe("20.00");
    expect(formatRemediationFactoryFixedDecimal(99.5, 0)).toBe("100");
    expect(formatRemediationFactoryFixedDecimal(1e20, 2)).toBe("100000000000000000000.00");
    expect(formatRemediationFactoryFixedDecimal(-0.004, 2)).toBe("0.00");
    expect(formatRemediationFactoryFixedDecimal(-9.995, 2)).toBe("-10.00");
  });

  it("rounds the stored input once without pre-rounding its significant digits", () => {
    expect(formatRemediationFactoryFixedDecimal(1.004999999999, 2)).toBe("1.00");
    expect(formatRemediationFactoryFixedDecimal(1.005, 2)).toBe("1.01");
    expect(formatRemediationFactoryFixedDecimal(1234567890123, 2)).toBe("1234567890123.00");
    expect(formatRemediationFactoryFixedDecimal(1e-7, 8)).toBe("0.00000010");
    expect(formatRemediationFactoryFixedDecimal(1e21, 2)).toBe("1000000000000000000000.00");
  });

  it("rounds a half-up risk-weighted value that toFixed drops", () => {
    const low = { riskWeightedOpen: 1.005 } as RemediationFactoryMetrics;
    const mid = { riskWeightedOpen: 1.015 } as RemediationFactoryMetrics;
    const below = { riskWeightedOpen: 1.004 } as RemediationFactoryMetrics;
    const age = { averageAgeDays: 1.15 } as RemediationFactoryMetrics;

    expect(buildRemediationFactoryExecutiveMetricTiles(low, true).find((tile) => tile.id === "risk-weighted-open")?.value).toBe("1.01");
    expect(buildRemediationFactoryExecutiveMetricTiles(mid, true).find((tile) => tile.id === "risk-weighted-open")?.value).toBe("1.02");
    expect(buildRemediationFactoryExecutiveMetricTiles(below, true).find((tile) => tile.id === "risk-weighted-open")?.value).toBe("1.00");
    expect(buildRemediationFactoryExecutiveMetricTiles(age, true).find((tile) => tile.id === "avg-age")?.value).toBe("1.2");
  });

  it("opens the open-findings tile on the product-line findings queue", () => {
    const metrics = { openFindings: 4 } as RemediationFactoryMetrics;
    const security = buildRemediationFactoryExecutiveMetricTiles(metrics, true, "security");
    const architecture = buildRemediationFactoryExecutiveMetricTiles(metrics, true, "architecture");

    expect(security.find((tile) => tile.id === "open-findings-queue")?.href).toBe(
      "/compliance/findings?filter=open",
    );
    expect(architecture.find((tile) => tile.id === "open-findings-queue")?.href).toBe(
      "/governance/findings?filter=open",
    );
  });
});
