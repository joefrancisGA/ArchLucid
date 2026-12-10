import { describe, expect, it } from "vitest";

import {
  shouldShowWorkingPracticeStartHonesty,
  WORKING_PRACTICE_START_HONESTY_SENTENCE,
  WORKING_PRACTICE_START_HONESTY_TEST_ID,
} from "@/lib/governance/working-practice-start-honesty";

describe("working practice start honesty (IH-026)", () => {
  it("shows when Working Practice door is selected", () => {
    expect(
      shouldShowWorkingPracticeStartHonesty({
        workingMode: true,
        selectedDoor: "rehearsal",
      }),
    ).toBe(true);
  });

  it("hides for Record door and Guided mode", () => {
    expect(
      shouldShowWorkingPracticeStartHonesty({
        workingMode: true,
        selectedDoor: "career",
      }),
    ).toBe(false);
    expect(
      shouldShowWorkingPracticeStartHonesty({
        workingMode: false,
        selectedDoor: "rehearsal",
      }),
    ).toBe(false);
  });

  it("names Practice and rejects Record-complete screenshot language", () => {
    expect(WORKING_PRACTICE_START_HONESTY_SENTENCE).toMatch(/Practice/i);
    expect(WORKING_PRACTICE_START_HONESTY_SENTENCE).toMatch(/Record-complete/i);
    expect(WORKING_PRACTICE_START_HONESTY_SENTENCE).toMatch(/rehearsal-stamped/i);
    expect(WORKING_PRACTICE_START_HONESTY_TEST_ID).toBe("working-practice-start-honesty");
  });
});
