import { describe, expect, it } from "vitest";

import type { ArchitectureReviewRecurrenceSchedule } from "@/lib/api/governance-stickiness-api";
import {
  RECURRENCE_SCHEDULE_LAST_VIEWED_STORAGE_KEY,
  resolveContinueLastRecurrenceSchedule,
  writeRecurrenceScheduleLastViewedId,
} from "@/lib/resolve-continue-last-recurrence-schedule";

function schedule(
  overrides: Partial<ArchitectureReviewRecurrenceSchedule> = {},
): ArchitectureReviewRecurrenceSchedule {
  return {
    scheduleId: "sched-1",
    sourceRunId: "run-1",
    name: "Weekly review",
    cronExpression: "0 8 * * 1",
    isEnabled: true,
    nextRunUtc: "2026-08-31T08:00:00.000Z",
    lastTriggeredUtc: "2026-08-24T08:00:00.000Z",
    ...overrides,
  };
}

describe("resolveContinueLastRecurrenceSchedule", () => {
  it("returns null when input is not an array", () => {
    expect(resolveContinueLastRecurrenceSchedule(null)).toBeNull();
    expect(resolveContinueLastRecurrenceSchedule({})).toBeNull();
    expect(resolveContinueLastRecurrenceSchedule("nope")).toBeNull();
    expect(resolveContinueLastRecurrenceSchedule([])).toBeNull();
  });

  it("falls back to the soonest next run when no stored id exists", () => {
    const match = resolveContinueLastRecurrenceSchedule([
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

  it("orders upcoming reviews by instant across timestamp offsets", () => {
    const match = resolveContinueLastRecurrenceSchedule([
      schedule({ scheduleId: "later", nextRunUtc: "2026-08-26T03:00:00-05:00" }),
      schedule({ scheduleId: "sooner", nextRunUtc: "2026-08-26T08:30:00+02:00" }),
    ]);

    expect(match?.scheduleId).toBe("sooner");
  });

  it("uses the most recently triggered review when no valid upcoming run exists", () => {
    const match = resolveContinueLastRecurrenceSchedule([
      schedule({ scheduleId: "older", nextRunUtc: "invalid", lastTriggeredUtc: "2026-08-24T09:00:00+02:00" }),
      schedule({ scheduleId: "newer", nextRunUtc: null, lastTriggeredUtc: "2026-08-24T08:00:00" }),
    ]);

    expect(match?.scheduleId).toBe("newer");
  });

  it("prefers the remembered schedule and falls back when it is no longer listed", () => {
    const remembered = schedule({
      scheduleId: "remembered",
      name: "Monthly review",
      nextRunUtc: "2026-09-07T08:00:00.000Z",
    });
    const sooner = schedule({
      scheduleId: "sooner",
      name: "Near-term review",
      nextRunUtc: "2026-08-26T08:00:00.000Z",
    });
    const key = RECURRENCE_SCHEDULE_LAST_VIEWED_STORAGE_KEY;
    const prior = window.localStorage.getItem(key);

    try {
      writeRecurrenceScheduleLastViewedId(" remembered ");

      expect(resolveContinueLastRecurrenceSchedule([sooner, remembered])).toEqual({
        scheduleId: "remembered",
        name: "Monthly review",
      });
      expect(resolveContinueLastRecurrenceSchedule([sooner])).toEqual({
        scheduleId: "sooner",
        name: "Near-term review",
      });
    } finally {
      if (prior === null) {
        window.localStorage.removeItem(key);
      } else {
        window.localStorage.setItem(key, prior);
      }
    }
  });
});
