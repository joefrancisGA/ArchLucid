import { describe, expect, it } from "vitest";

import {
  ADVISORY_SCHEDULE_LAST_VIEWED_STORAGE_KEY,
  resolveContinueLastAdvisorySchedule,
  writeAdvisoryScheduleLastViewedId,
} from "@/lib/resolve-continue-last-advisory-schedule";
import type { AdvisoryScanSchedule } from "@/types/advisory-scheduling";

function schedule(overrides: Partial<AdvisoryScanSchedule> = {}): AdvisoryScanSchedule {
  return {
    scheduleId: "sched-1",
    tenantId: "t1",
    workspaceId: "w1",
    projectId: "p1",
    runProjectSlug: "default",
    name: "Weekly advisory scan",
    cronExpression: "0 8 * * 1",
    isEnabled: true,
    createdUtc: "2026-08-01T00:00:00.000Z",
    nextRunUtc: "2026-08-31T08:00:00.000Z",
    lastRunUtc: "2026-08-24T08:00:00.000Z",
    ...overrides,
  };
}

describe("resolveContinueLastAdvisorySchedule", () => {
  it("returns null when input is not an array", () => {
    expect(resolveContinueLastAdvisorySchedule(null)).toBeNull();
    expect(resolveContinueLastAdvisorySchedule({})).toBeNull();
    expect(resolveContinueLastAdvisorySchedule("nope")).toBeNull();
    expect(resolveContinueLastAdvisorySchedule([])).toBeNull();
  });

  it("falls back to the soonest next scan when no stored id exists", () => {
    const match = resolveContinueLastAdvisorySchedule([
      schedule({
        scheduleId: "later",
        name: "Later",
        nextRunUtc: "2026-09-07T08:00:00.000Z",
      }),
      schedule({
        scheduleId: "sooner",
        name: "Sooner",
        nextRunUtc: "2026-08-26T08:00:00.000Z",
      }),
    ]);

    expect(match?.scheduleId).toBe("sooner");
    expect(match?.name).toBe("Sooner");
  });

  it("orders upcoming scans by instant across timestamp offsets", () => {
    const match = resolveContinueLastAdvisorySchedule([
      schedule({ scheduleId: "later", nextRunUtc: "2026-08-26T04:00:00-04:00" }),
      schedule({ scheduleId: "sooner", nextRunUtc: "2026-08-26T09:00:00+02:00" }),
    ]);

    expect(match?.scheduleId).toBe("sooner");
  });

  it("uses the newest creation instant when no valid upcoming scan exists", () => {
    const match = resolveContinueLastAdvisorySchedule([
      schedule({ scheduleId: "older", nextRunUtc: "invalid", createdUtc: "2026-08-01T09:00:00+02:00" }),
      schedule({ scheduleId: "newer", nextRunUtc: null, createdUtc: "2026-08-01T08:00:00" }),
    ]);

    expect(match?.scheduleId).toBe("newer");
  });

  it("prefers the remembered advisory schedule and reranks when it disappears", () => {
    const preferred = schedule({ scheduleId: "remembered", name: "Monthly advisory", nextRunUtc: "2026-09-08T08:00:00Z" });
    const other = schedule({ scheduleId: "fallback-winner", name: "Weekly advisory", nextRunUtc: "2026-08-25T08:00:00Z" });
    const key = ADVISORY_SCHEDULE_LAST_VIEWED_STORAGE_KEY;
    const prior = window.localStorage.getItem(key);

    try {
      writeAdvisoryScheduleLastViewedId(" remembered ");

      expect(resolveContinueLastAdvisorySchedule([other, preferred])?.scheduleId).toBe("remembered");
      const unremembered = { ...preferred, scheduleId: "fallback-loser" };
      expect(resolveContinueLastAdvisorySchedule([unremembered, other])?.scheduleId).toBe("fallback-winner");
    } finally {
      if (prior === null) {
        window.localStorage.removeItem(key);
      } else {
        window.localStorage.setItem(key, prior);
      }
    }
  });
});
