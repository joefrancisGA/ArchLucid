import { describe, expect, it } from "vitest";

import { reviewMeetingPacketStepRequiresWorkingViewHonesty } from "./review-meeting-packet-working-view-step-ids";

describe("reviewMeetingPacketStepRequiresWorkingViewHonesty", () => {
  it("includes diagram, findings, and sponsor synopsis only", () => {
    expect(reviewMeetingPacketStepRequiresWorkingViewHonesty("diagram")).toBe(true);
    expect(reviewMeetingPacketStepRequiresWorkingViewHonesty("findings")).toBe(true);
    expect(reviewMeetingPacketStepRequiresWorkingViewHonesty("sponsor-synopsis")).toBe(true);
    expect(reviewMeetingPacketStepRequiresWorkingViewHonesty("meeting-capture")).toBe(false);
    expect(reviewMeetingPacketStepRequiresWorkingViewHonesty("decisions")).toBe(false);
  });
});
