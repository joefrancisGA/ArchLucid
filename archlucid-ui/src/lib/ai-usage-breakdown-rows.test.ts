import { describe, expect, it } from "vitest";

import { buildBreakdownRows } from "@/lib/ai-usage-breakdown-rows";
import type { LlmCostReportingDashboard } from "@/lib/llm-cost-reporting";

const reporting: LlmCostReportingDashboard = {
  daily: [],
  byWorkspaceProject: [
    {
      workspaceId: "north", workspaceName: "North", projectId: "shared", projectName: "Claims",
      estimatedCostUsd: 6, promptTokens: 100, completionTokens: 10,
    },
    {
      workspaceId: "north", workspaceName: "North", projectId: "support", projectName: "Support",
      estimatedCostUsd: 4, promptTokens: 80, completionTokens: 7,
    },
    {
      workspaceId: "south", workspaceName: "South", projectId: "shared", projectName: "Claims",
      estimatedCostUsd: 10, promptTokens: 200, completionTokens: 16,
    },
  ],
  topRuns: [],
  currency: "USD",
  isMocked: false,
};

describe("buildBreakdownRows", () => {
  it("combines project spend and tokens into one row per workspace", () => {
    expect(buildBreakdownRows("workspace", reporting, null)).toMatchObject([
      {
        key: "north", name: "North", estimatedCostUsd: 10, promptTokens: 180,
        completionTokens: 17, percentOfTotal: 50, usageCount: null,
      },
      {
        key: "south", name: "South", estimatedCostUsd: 10, promptTokens: 200,
        completionTokens: 16, percentOfTotal: 50, usageCount: null,
      },
    ]);
  });

  it("keeps project IDs scoped to each workspace and does not infer call counts", () => {
    expect(buildBreakdownRows("project", reporting, null)).toMatchObject([
      { key: "south:shared", estimatedCostUsd: 10, percentOfTotal: 50, usageCount: null },
      { key: "north:shared", estimatedCostUsd: 6, percentOfTotal: 30, usageCount: null },
      { key: "north:support", estimatedCostUsd: 4, percentOfTotal: 20, usageCount: null },
    ]);
  });
});
