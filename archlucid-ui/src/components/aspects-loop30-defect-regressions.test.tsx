import { describe, expect, it } from "vitest";

import { AI_USAGE_SELECTABLE_DAILY_METRICS } from "@/lib/administration/ai-usage-daily-metric-url";
import { parseSettingsMasterSearchQuery } from "@/lib/administration/settings-master-search-url";
import { dailyMetricValue } from "@/lib/ai-usage-dashboard-formatters";
import { tryWorkbookAgentModelCatalogDemoFallback } from "@/lib/internal/agent-model-catalog-demo-fallback";

describe("ASPECTS-FE-D-48133-settings-master-search-trim", () => {
  it("trims query text like help hub search parsers", () => {
    expect(parseSettingsMasterSearchQuery(" policy ")).toBe("policy");
    expect(parseSettingsMasterSearchQuery("  ")).toBe("");
  });
});

describe("ASPECTS-FE-D-48165-agent-model-catalog-demo-fallback-on-api-failure", () => {
  it("does not return workbook demo rows outside development", () => {
    const originalEnv = process.env.NODE_ENV;

    try {
      process.env.NODE_ENV = "production";
      expect(tryWorkbookAgentModelCatalogDemoFallback()).toBeNull();

      process.env.NODE_ENV = "development";
      expect(tryWorkbookAgentModelCatalogDemoFallback()?.length).toBeGreaterThan(0);
    } finally {
      process.env.NODE_ENV = originalEnv;
    }
  });
});

describe("ASPECTS-FE-D-48172-ai-usage-daily-operations-requests-proxy", () => {
  it("returns null for operation/request metrics without API counts", () => {
    const bucket = {
      bucketUtc: "2026-01-01T00:00:00Z",
      estimatedCostUsd: 12,
      promptTokens: 100,
      completionTokens: 50,
    };

    expect(dailyMetricValue(bucket, "operations")).toBeNull();
    expect(dailyMetricValue(bucket, "requests")).toBeNull();
    expect(dailyMetricValue(bucket, "tokens")).toBe(150);
  });
});

describe("ASPECTS-FE-D-48172-ai-usage-metric-chips-source", () => {
  it("limits selectable daily metrics to cost and tokens only", () => {
    expect([...AI_USAGE_SELECTABLE_DAILY_METRICS]).toEqual(["cost", "tokens"]);
    expect(AI_USAGE_SELECTABLE_DAILY_METRICS).not.toContain("operations");
    expect(AI_USAGE_SELECTABLE_DAILY_METRICS).not.toContain("requests");
  });
});