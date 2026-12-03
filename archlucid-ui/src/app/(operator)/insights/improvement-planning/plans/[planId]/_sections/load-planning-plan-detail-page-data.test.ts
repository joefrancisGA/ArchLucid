import { beforeEach, describe, expect, it, vi } from "vitest";

import { fetchLearningPlanDetail, fetchLearningPlans } from "@/lib/api/learning-evolution-api";

import { loadPlanningPlanDetailPageData } from "./load-planning-plan-detail-page-data";

vi.mock("@/lib/api/learning-evolution-api", () => ({
  fetchLearningPlanDetail: vi.fn(),
  fetchLearningPlans: vi.fn(),
}));

describe("loadPlanningPlanDetailPageData", () => {
  beforeEach(() => {
    vi.resetAllMocks();
  });

  it("keeps the loaded plan when only the optional navigation list fails", async () => {
    const plan: Awaited<ReturnType<typeof fetchLearningPlanDetail>> = {
      planId: "plan-one",
      themeId: "theme-one",
      title: "Test plan",
      summary: "Test summary",
      priorityScore: 1,
      status: "Open",
      createdUtc: "2026-01-01T00:00:00Z",
      actionSteps: [],
      evidenceCounts: {},
    };
    vi.mocked(fetchLearningPlanDetail).mockResolvedValue(plan);
    vi.mocked(fetchLearningPlans).mockRejectedValue(new Error("List unavailable"));

    await expect(loadPlanningPlanDetailPageData(" plan-one ")).resolves.toEqual({
      planId: "plan-one",
      plan,
      plans: [],
      failure: null,
    });
    expect(fetchLearningPlanDetail).toHaveBeenCalledWith("plan-one");
  });

  it("does not mask a failure to load the detail itself", async () => {
    vi.mocked(fetchLearningPlanDetail).mockRejectedValue(new Error("Detail unavailable"));
    vi.mocked(fetchLearningPlans).mockResolvedValue({ plans: [] });

    await expect(loadPlanningPlanDetailPageData("plan-one")).resolves.toMatchObject({
      plan: null,
      plans: [],
      failure: { message: "Detail unavailable" },
    });
  });
});
